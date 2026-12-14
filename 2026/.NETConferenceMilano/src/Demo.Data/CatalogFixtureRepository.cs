using System.Buffers.Binary;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace Demo.Data;

public static class CatalogFixtureRepository
{
    public const int CurrentDatasetVersion = 3;
    public const int EmbeddingDimensions = 1536;
    public const int ExpectedCategoryCount = 12;
    public const int ExpectedProductCount = 110;
    public const int ExpectedCuratedProductCount = 40;
    public const int ExpectedReviewCount = 300;
    public const int ExpectedQueryCount = 6;

    private const int EmbeddingBatchSize = 32;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public static async Task<CatalogFixture> LoadScalarsAsync(
        string fixtureDirectory,
        CancellationToken cancellationToken = default)
    {
        var catalogPath = Path.Combine(fixtureDirectory, "catalog.json");
        if (!File.Exists(catalogPath))
        {
            throw new FileNotFoundException(
                $"The scalar catalog fixture was not found at '{catalogPath}'.",
                catalogPath);
        }

        await using var stream = File.OpenRead(catalogPath);
        var catalog = await JsonSerializer.DeserializeAsync<CatalogFixture>(
                stream,
                JsonOptions,
                cancellationToken)
            ?? throw new InvalidDataException("The catalog fixture cannot be null.");

        ValidateScalars(catalog);
        return catalog;
    }

    public static async Task<CompleteCatalogFixture> LoadCompleteAsync(
        string fixtureDirectory,
        CancellationToken cancellationToken = default)
    {
        var catalog = await LoadScalarsAsync(fixtureDirectory, cancellationToken);
        var manifestPath = Path.Combine(fixtureDirectory, "embedding-manifest.json");
        if (!File.Exists(manifestPath))
        {
            throw new InvalidOperationException(
                $"Embedding fixture manifest is missing at '{manifestPath}'. " +
                "Run the explicit local Ollama fixture-generation step before starting either demo app.");
        }

        await using var manifestStream = File.OpenRead(manifestPath);
        var manifest = await JsonSerializer.DeserializeAsync<EmbeddingFixtureManifest>(
                manifestStream,
                JsonOptions,
                cancellationToken)
            ?? throw new InvalidDataException("The embedding fixture manifest cannot be null.");

        ValidateManifest(catalog, manifest);

        var tagsPath = Path.Combine(fixtureDirectory, "tags.json");
        if (!File.Exists(tagsPath))
        {
            throw new FileNotFoundException(
                $"Product tags fixture was not found at '{tagsPath}'.",
                tagsPath);
        }

        await using var tagsStream = File.OpenRead(tagsPath);
        var tags = await JsonSerializer.DeserializeAsync<ProductTagsFixture>(
                tagsStream,
                JsonOptions,
                cancellationToken)
            ?? throw new InvalidDataException("The product tags fixture cannot be null.");
        ValidateTags(catalog, tags);

        var productEmbeddingPath = Path.Combine(fixtureDirectory, "product-embeddings.f32");
        var queryEmbeddingPath = Path.Combine(fixtureDirectory, "query-embeddings.f32");

        var productEmbeddings = await ReadVectorsAsync(
            productEmbeddingPath,
            ExpectedProductCount,
            cancellationToken);
        var queryEmbeddings = await ReadVectorsAsync(
            queryEmbeddingPath,
            ExpectedQueryCount,
            cancellationToken);

        return new CompleteCatalogFixture(catalog, manifest, tags, productEmbeddings, queryEmbeddings);
    }

    public static async Task<EmbeddingFixtureManifest> GenerateEmbeddingsAsync(
        string fixtureDirectory,
        string modelName,
        string provider,
        IEmbeddingGenerator<string, Embedding<float>> generator,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentNullException.ThrowIfNull(generator);

        var catalog = await LoadScalarsAsync(fixtureDirectory, cancellationToken);
        var productPath = Path.Combine(fixtureDirectory, "product-embeddings.f32");
        var queryPath = Path.Combine(fixtureDirectory, "query-embeddings.f32");
        var manifestPath = Path.Combine(fixtureDirectory, "embedding-manifest.json");
        var productTempPath = productPath + ".tmp";
        var queryTempPath = queryPath + ".tmp";
        var manifestTempPath = manifestPath + ".tmp";

        var outputPaths = new[]
        {
            productPath,
            queryPath,
            manifestPath,
            productTempPath,
            queryTempPath,
            manifestTempPath
        };

        var existingPath = outputPaths.FirstOrDefault(File.Exists);
        if (existingPath is not null)
        {
            throw new InvalidOperationException(
                $"Embedding output already exists at '{existingPath}'. Remove the exact existing output files " +
                "explicitly before regenerating; the generator never overwrites a fixture.");
        }

        var categoryNames = catalog.Categories.ToDictionary(category => category.Id, category => category.Name);
        var productTexts = catalog.Products
            .Select(product => BuildProductEmbeddingText(product, categoryNames[product.CategoryId]))
            .ToArray();
        var queryTexts = catalog.Queries.Select(query => query.Text).ToArray();

        try
        {
            await GenerateVectorFileAsync(
                productTempPath,
                productTexts,
                generator,
                cancellationToken);
            await GenerateVectorFileAsync(
                queryTempPath,
                queryTexts,
                generator,
                cancellationToken);

            var manifest = new EmbeddingFixtureManifest
            {
                DatasetVersion = catalog.Version,
                ModelName = modelName,
                Provider = provider,
                Dimensions = EmbeddingDimensions,
                CategoryCount = catalog.Categories.Count,
                CuratedProductCount = catalog.Products.Count(product => product.IsCurated),
                ProductCount = catalog.Products.Count,
                ReviewCount = catalog.Reviews.Count,
                QueryCount = catalog.Queries.Count
            };

            await using (var manifestStream = new FileStream(
                             manifestTempPath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             4096,
                             FileOptions.Asynchronous))
            {
                await JsonSerializer.SerializeAsync(
                    manifestStream,
                    manifest,
                    JsonOptions,
                    cancellationToken);
                await manifestStream.FlushAsync(cancellationToken);
            }

            File.Move(productTempPath, productPath);
            File.Move(queryTempPath, queryPath);
            File.Move(manifestTempPath, manifestPath);

            return manifest;
        }
        catch
        {
            DeleteIfExists(productTempPath);
            DeleteIfExists(queryTempPath);
            DeleteIfExists(manifestTempPath);
            throw;
        }
    }

    public static string BuildProductEmbeddingText(ProductFixture product, string categoryName)
        => $"{product.Name}. {product.Description} Categoria: {categoryName}. Marca: {product.Brand}.";

    private static void ValidateScalars(CatalogFixture catalog)
    {
        if (catalog.Version != CurrentDatasetVersion)
        {
            throw new InvalidDataException(
                $"Unsupported catalog fixture version {catalog.Version}; expected {CurrentDatasetVersion}.");
        }

        if (catalog.Categories.Count != ExpectedCategoryCount
            || catalog.Products.Count != ExpectedProductCount
            || catalog.Products.Count(product => product.IsCurated) != ExpectedCuratedProductCount
            || catalog.Reviews.Count != ExpectedReviewCount
            || catalog.Queries.Count != ExpectedQueryCount)
        {
            throw new InvalidDataException(
                "Catalog fixture counts do not match the versioned demo dataset " +
                $"({ExpectedCategoryCount} categories, {ExpectedProductCount} products, " +
                $"{ExpectedReviewCount} reviews, {ExpectedQueryCount} queries).");
        }

        if (catalog.Categories.Select(category => category.Id).Distinct().Count() != catalog.Categories.Count
            || catalog.Categories.Select(category => category.Name)
                .Distinct(StringComparer.Ordinal).Count() != catalog.Categories.Count
            || catalog.Products.Select(product => product.Code).Distinct(StringComparer.Ordinal).Count()
                != catalog.Products.Count
            || catalog.Queries.Select(query => query.Id).Distinct(StringComparer.Ordinal).Count()
                != catalog.Queries.Count)
        {
            throw new InvalidDataException("The catalog fixture contains duplicate category, product, or query keys.");
        }

        var categoryIds = catalog.Categories.Select(category => category.Id).ToHashSet();
        var productCodes = catalog.Products.Select(product => product.Code).ToHashSet(StringComparer.Ordinal);

        if (catalog.Products.Any(product =>
                !categoryIds.Contains(product.CategoryId)
                || (product.Type != "physical" && product.Type != "digital")
                || string.IsNullOrWhiteSpace(product.Name)
                || string.IsNullOrWhiteSpace(product.Description)))
        {
            throw new InvalidDataException("The catalog fixture contains an invalid product.");
        }

        var reviewSequences = catalog.Reviews.Select(review => review.Sequence).ToHashSet();
        if (catalog.Reviews.Any(review =>
                !productCodes.Contains(review.ProductCode)
                || review.Rating is < 1 or > 5
                || review.Sequence < 1)
            || reviewSequences.Count != catalog.Reviews.Count
            || !reviewSequences.SetEquals(Enumerable.Range(1, catalog.Reviews.Count)))
        {
            throw new InvalidDataException("The catalog fixture contains an invalid review.");
        }

        if (catalog.Queries.Any(query =>
                string.IsNullOrWhiteSpace(query.Text)
                || query.ExpectedProductCodes.Any(code => !productCodes.Contains(code))))
        {
            throw new InvalidDataException("The catalog fixture contains an invalid prepared query.");
        }
    }

    private static void ValidateManifest(CatalogFixture catalog, EmbeddingFixtureManifest manifest)
    {
        if (manifest.DatasetVersion != catalog.Version
            || manifest.Dimensions != EmbeddingDimensions
            || manifest.CategoryCount != catalog.Categories.Count
            || manifest.CuratedProductCount != catalog.Products.Count(product => product.IsCurated)
            || manifest.ProductCount != catalog.Products.Count
            || manifest.ReviewCount != catalog.Reviews.Count
            || manifest.QueryCount != catalog.Queries.Count
            || string.IsNullOrWhiteSpace(manifest.ModelName)
            || string.IsNullOrWhiteSpace(manifest.Provider))
        {
            throw new InvalidOperationException(
                "Embedding manifest metadata does not match the scalar catalog fixture.");
        }
    }

    private static void ValidateTags(CatalogFixture catalog, ProductTagsFixture tags)
    {
        var productCodes = catalog.Products
            .Select(product => product.Code)
            .ToHashSet(StringComparer.Ordinal);
        var taggedProductCodes = tags.TagsByProductCode.Keys.ToHashSet(StringComparer.Ordinal);

        if (tags.DatasetVersion != catalog.Version || !taggedProductCodes.SetEquals(productCodes))
        {
            throw new InvalidDataException(
                "Product tags must have the catalog dataset version and exactly one entry per product code.");
        }

        if (tags.TagsByProductCode.Values.Any(productTags =>
                productTags.Any(string.IsNullOrWhiteSpace)
                || productTags.Distinct(StringComparer.Ordinal).Count() != productTags.Count))
        {
            throw new InvalidDataException(
                "Product tags cannot contain blank or duplicate values.");
        }
    }

    private static async Task GenerateVectorFileAsync(
        string temporaryPath,
        IReadOnlyList<string> inputs,
        IEmbeddingGenerator<string, Embedding<float>> generator,
        CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            temporaryPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        for (var start = 0; start < inputs.Count; start += EmbeddingBatchSize)
        {
            var batch = inputs.Skip(start).Take(EmbeddingBatchSize).ToArray();
            var embeddings = await generator.GenerateAsync(
                batch,
                new EmbeddingGenerationOptions { Dimensions = EmbeddingDimensions },
                cancellationToken);
            if (embeddings.Count != batch.Length)
            {
                throw new InvalidDataException(
                    $"The embedding provider returned {embeddings.Count} vectors for {batch.Length} inputs.");
            }

            var bytes = new byte[batch.Length * EmbeddingDimensions * sizeof(float)];
            var offset = 0;
            foreach (var embedding in embeddings)
            {
                var vector = embedding.Vector.Span;
                ValidateVector(vector);

                foreach (var value in vector)
                {
                    BinaryPrimitives.WriteInt32LittleEndian(
                        bytes.AsSpan(offset, sizeof(float)),
                        BitConverter.SingleToInt32Bits(value));
                    offset += sizeof(float);
                }
            }

            await stream.WriteAsync(bytes, cancellationToken);
        }

        await stream.FlushAsync(cancellationToken);
    }

    private static async Task<IReadOnlyList<float[]>> ReadVectorsAsync(
        string path,
        int vectorCount,
        CancellationToken cancellationToken)
    {
        var expectedBytes = (long)vectorCount * EmbeddingDimensions * sizeof(float);
        var fileInfo = new FileInfo(path);
        if (!fileInfo.Exists || fileInfo.Length != expectedBytes)
        {
            throw new InvalidDataException(
                $"Embedding file '{path}' must contain exactly {vectorCount} vectors of " +
                $"{EmbeddingDimensions} float32 values.");
        }

        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        var vectors = new List<float[]>(vectorCount);
        var offset = 0;

        for (var vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
        {
            var vector = new float[EmbeddingDimensions];
            for (var dimension = 0; dimension < EmbeddingDimensions; dimension++)
            {
                var bits = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset, sizeof(float)));
                vector[dimension] = BitConverter.Int32BitsToSingle(bits);
                offset += sizeof(float);
            }

            ValidateVector(vector);
            vectors.Add(vector);
        }

        return vectors;
    }

    private static void ValidateVector(ReadOnlySpan<float> vector)
    {
        if (vector.Length != EmbeddingDimensions)
        {
            throw new InvalidDataException(
                $"Embedding vectors must contain exactly {EmbeddingDimensions} values.");
        }

        var hasNonZeroValue = false;
        foreach (var value in vector)
        {
            if (!float.IsFinite(value))
            {
                throw new InvalidDataException("Embedding vectors cannot contain NaN or infinite values.");
            }

            hasNonZeroValue |= value != 0;
        }

        if (!hasNonZeroValue)
        {
            throw new InvalidDataException("Embedding vectors cannot be entirely zero.");
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
