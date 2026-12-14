using System.Data;
using System.Globalization;
using Demo.Data;
using Microsoft.EntityFrameworkCore;

namespace Demo.Net11.Data;

public static class CatalogSeeder
{
    private const int MinimumVectorCount = 100;
    private const int PreviousDatasetVersion = 2;
    private const string VectorIndexName = "IX_Products_Embedding";
    private const string FullTextCatalogName = "net11_catalog";
    private const string ProductTableName = "[net11].[Products]";

    public static async Task InitializeAsync(
        IDbContextFactory<DemoDbContext> contextFactory,
        string fixtureDirectory,
        CancellationToken cancellationToken = default)
    {
        var fixture = await CatalogFixtureRepository.LoadCompleteAsync(fixtureDirectory, cancellationToken);

        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var manifestRows = await dbContext.DemoSeedManifests
            .AsNoTracking()
            .OrderBy(manifest => manifest.Id)
            .ToListAsync(cancellationToken);
        var counts = await GetCountsAsync(dbContext, cancellationToken);

        if (manifestRows.Count == 0)
        {
            if (!counts.IsEmpty || await HasVectorIndexAsync(dbContext, cancellationToken))
            {
                throw new InvalidOperationException(
                    "The net11 schema contains catalog data or a vector index but no seed manifest. " +
                    "Restore the schema explicitly before seeding; no data was changed.");
            }

            await SeedEmptyDatabaseAsync(contextFactory, fixture, cancellationToken);

            await using var verifyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var seededManifest = await verifyContext.DemoSeedManifests
                .AsNoTracking()
                .SingleAsync(manifest => manifest.Id == 1, cancellationToken);
            VerifyManifest(seededManifest, fixture);
            await VerifyCountsAsync(verifyContext, fixture, cancellationToken);
            await VerifyMinimumVectorCountAsync(verifyContext, cancellationToken);
            await CreateVectorIndexAsync(verifyContext, cancellationToken);
        }
        else
        {
            if (manifestRows.Count != 1)
            {
                throw new InvalidOperationException("The net11 schema must contain exactly one seed manifest.");
            }

            VerifyCounts(counts, fixture);

            if (manifestRows[0].DatasetVersion == PreviousDatasetVersion)
            {
                VerifyManifest(manifestRows[0], fixture, PreviousDatasetVersion);
                if (!await HasVectorIndexAsync(dbContext, cancellationToken))
                {
                    throw new InvalidOperationException(
                        "The net11 schema needs the tag-fixture update, but its vector index is missing. " +
                        "Restore the index explicitly before retrying; startup will not rebuild it.");
                }

                await UpgradeTagsAsync(contextFactory, fixture, cancellationToken);
            }
            else
            {
                VerifyManifest(manifestRows[0], fixture);
                if (!await HasVectorIndexAsync(dbContext, cancellationToken))
                {
                    throw new InvalidOperationException(
                        "The net11 seed manifest is present, but its vector index is missing. " +
                        "Restore the index explicitly; startup will not rebuild it.");
                }
            }
        }

        await WaitForFullTextPopulationAsync(dbContext, cancellationToken);
    }

    private static async Task SeedEmptyDatabaseAsync(
        IDbContextFactory<DemoDbContext> contextFactory,
        CompleteCatalogFixture fixture,
        CancellationToken cancellationToken)
    {
        await using var strategyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var strategy = strategyContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var counts = await GetCountsAsync(dbContext, cancellationToken);
            if (!counts.IsEmpty)
            {
                throw new InvalidOperationException(
                    "The net11 schema changed after seed inspection. No rows were inserted; inspect and restore it explicitly.");
            }

            var categories = fixture.Catalog.Categories
                .Select(category => new Category { Name = category.Name })
                .ToArray();
            dbContext.Categories.AddRange(categories);
            await dbContext.SaveChangesAsync(cancellationToken);

            var categoryIds = categories.ToDictionary(
                category => category.Name,
                category => category.Id,
                StringComparer.Ordinal);
            var categoryIdsByFixtureId = fixture.Catalog.Categories.ToDictionary(
                category => category.Id,
                category => categoryIds[category.Name]);
            foreach (var category in fixture.Catalog.Categories)
            {
                if (!categoryIds.TryGetValue(category.Name, out var actualId) || actualId != category.Id)
                {
                    throw new InvalidOperationException(
                        $"Category '{category.Name}' received ID {actualId}, expected {category.Id}.");
                }
            }

            var products = fixture.Catalog.Products
                .Select((product, index) => CreateProduct(
                    product,
                    categoryIdsByFixtureId[product.CategoryId],
                    fixture.ProductEmbeddings[index],
                    fixture.Tags.TagsByProductCode[product.Code]))
                .ToArray();
            dbContext.Products.AddRange(products);
            await dbContext.SaveChangesAsync(cancellationToken);

            var productIdsByCode = products.ToDictionary(
                product => product.ProductInfo.Code,
                product => product.Id,
                StringComparer.Ordinal);
            var reviews = fixture.Catalog.Reviews
                .Select(review => new ProductReview
                {
                    ProductId = productIdsByCode[review.ProductCode],
                    Rating = review.Rating,
                    Title = review.Title,
                    Body = review.Body,
                    CreatedAtUtc = review.CreatedAtUtc
                })
                .ToArray();
            dbContext.ProductReviews.AddRange(reviews);
            await dbContext.SaveChangesAsync(cancellationToken);

            dbContext.DemoSeedManifests.Add(CreateManifest(fixture));
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });
    }

    private static Product CreateProduct(
        ProductFixture fixture,
        int categoryId,
        float[] embedding,
        IReadOnlyList<string> tags)
    {
        var productInfo = new ProductInfo { Code = fixture.Code };
        var details = new ProductDetails
        {
            Brand = fixture.Brand,
            WeightGrams = fixture.WeightGrams
        };
        var specifications = new ProductSpecifications
        {
            Material = fixture.Specifications.Material,
            Dimensions = new ProductDimensions
            {
                LengthCentimeters = fixture.Specifications.Dimensions.LengthCentimeters,
                WidthCentimeters = fixture.Specifications.Dimensions.WidthCentimeters,
                HeightCentimeters = fixture.Specifications.Dimensions.HeightCentimeters
            },
            CareInstructions = fixture.Specifications.CareInstructions
        };
        var vector = new Microsoft.Data.SqlTypes.SqlVector<float>(embedding.AsMemory());

        return fixture.Type switch
        {
            "physical" => new PhysicalProduct
            {
                ProductInfo = productInfo,
                Name = fixture.Name,
                Description = fixture.Description,
                Price = fixture.Price,
                CategoryId = categoryId,
                Details = details,
                Specifications = specifications,
                Tags = [.. tags],
                Embedding = vector,
                InventoryQuantity = fixture.InventoryQuantity
                    ?? throw new InvalidDataException(
                        $"Physical product '{fixture.Code}' has no inventory quantity.")
            },
            "digital" => new DigitalProduct
            {
                ProductInfo = productInfo,
                Name = fixture.Name,
                Description = fixture.Description,
                Price = fixture.Price,
                CategoryId = categoryId,
                Details = details,
                Specifications = specifications,
                Tags = [.. tags],
                Embedding = vector,
                DownloadFormat = fixture.DownloadFormat
                    ?? throw new InvalidDataException(
                        $"Digital product '{fixture.Code}' has no download format."),
                FileSizeBytes = fixture.FileSizeBytes
                    ?? throw new InvalidDataException(
                        $"Digital product '{fixture.Code}' has no file size.")
            },
            _ => throw new InvalidDataException($"Unsupported product type '{fixture.Type}'.")
        };
    }

    private static DemoSeedManifest CreateManifest(CompleteCatalogFixture fixture)
        => new()
        {
            Id = 1,
            DatasetVersion = fixture.Manifest.DatasetVersion,
            ModelName = fixture.Manifest.ModelName,
            Provider = fixture.Manifest.Provider,
            EmbeddingDimensions = fixture.Manifest.Dimensions,
            CategoryCount = fixture.Catalog.Categories.Count,
            ProductCount = fixture.Catalog.Products.Count,
            PhysicalProductCount = fixture.Catalog.Products.Count(product => product.Type == "physical"),
            DigitalProductCount = fixture.Catalog.Products.Count(product => product.Type == "digital"),
            ReviewCount = fixture.Catalog.Reviews.Count
        };

    private static async Task<DatabaseCounts> GetCountsAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
        => new(
            await dbContext.Categories.CountAsync(cancellationToken),
            await dbContext.Products.CountAsync(cancellationToken),
            await dbContext.PhysicalProducts.CountAsync(cancellationToken),
            await dbContext.DigitalProducts.CountAsync(cancellationToken),
            await dbContext.ProductReviews.CountAsync(cancellationToken),
            await dbContext.DemoSeedManifests.CountAsync(cancellationToken));

    private static void VerifyManifest(
        DemoSeedManifest actual,
        CompleteCatalogFixture fixture,
        int? expectedDatasetVersion = null)
    {
        var expected = CreateManifest(fixture);
        if (expectedDatasetVersion.HasValue)
        {
            expected.DatasetVersion = expectedDatasetVersion.Value;
        }

        if (actual.Id != expected.Id
            || actual.DatasetVersion != expected.DatasetVersion
            || actual.ModelName != expected.ModelName
            || actual.Provider != expected.Provider
            || actual.EmbeddingDimensions != expected.EmbeddingDimensions
            || actual.CategoryCount != expected.CategoryCount
            || actual.ProductCount != expected.ProductCount
            || actual.PhysicalProductCount != expected.PhysicalProductCount
            || actual.DigitalProductCount != expected.DigitalProductCount
            || actual.ReviewCount != expected.ReviewCount)
        {
            throw new InvalidOperationException(
                "The net11 seed manifest does not match the current fixture. Restore the schema explicitly.");
        }
    }

    private static async Task UpgradeTagsAsync(
        IDbContextFactory<DemoDbContext> contextFactory,
        CompleteCatalogFixture fixture,
        CancellationToken cancellationToken)
    {
        await using var strategyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var strategy = strategyContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var products = await dbContext.Products.ToListAsync(cancellationToken);
            var fixtureCodes = fixture.Catalog.Products
                .Select(product => product.Code)
                .ToHashSet(StringComparer.Ordinal);
            var databaseCodes = products
                .Select(product => product.ProductInfo.Code)
                .ToHashSet(StringComparer.Ordinal);
            if (!databaseCodes.SetEquals(fixtureCodes))
            {
                throw new InvalidOperationException(
                    "The net11 product codes do not match the tag fixture. No tag updates were committed.");
            }

            foreach (var product in products)
            {
                product.Tags = [.. fixture.Tags.TagsByProductCode[product.ProductInfo.Code]];
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        });

        await using var verifyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await VerifyMinimumVectorCountAsync(verifyContext, cancellationToken);
        if (!await HasVectorIndexAsync(verifyContext, cancellationToken))
        {
            throw new InvalidOperationException(
                "The net11 tag-fixture update completed, but its vector index is missing. " +
                "Restore the index explicitly; startup will not rebuild it.");
        }

        var manifest = await verifyContext.DemoSeedManifests
            .SingleAsync(item => item.Id == 1, cancellationToken);
        manifest.DatasetVersion = fixture.Manifest.DatasetVersion;
        await verifyContext.SaveChangesAsync(cancellationToken);
        VerifyManifest(manifest, fixture);
    }

    private static void VerifyCounts(DatabaseCounts actual, CompleteCatalogFixture fixture)
    {
        var expectedPhysicalCount = fixture.Catalog.Products.Count(product => product.Type == "physical");
        var expectedDigitalCount = fixture.Catalog.Products.Count(product => product.Type == "digital");
        if (actual.Categories != fixture.Catalog.Categories.Count
            || actual.Products != fixture.Catalog.Products.Count
            || actual.PhysicalProducts != expectedPhysicalCount
            || actual.DigitalProducts != expectedDigitalCount
            || actual.Reviews != fixture.Catalog.Reviews.Count
            || actual.Manifests != 1)
        {
            throw new InvalidOperationException(
                "The net11 table counts do not match the seed manifest. Restore the schema explicitly.");
        }
    }

    private static async Task CreateVectorIndexAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            $"""
            SET QUOTED_IDENTIFIER ON;
            CREATE VECTOR INDEX [{VectorIndexName}]
            ON {ProductTableName} ([Embedding])
            WITH (METRIC = 'cosine', TYPE = 'DiskANN');
            """,
            cancellationToken);
    }

    private static async Task VerifyCountsAsync(
        DemoDbContext dbContext,
        CompleteCatalogFixture fixture,
        CancellationToken cancellationToken)
        => VerifyCounts(await GetCountsAsync(dbContext, cancellationToken), fixture);

    private static async Task VerifyMinimumVectorCountAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var count = await ExecuteScalarAsync(
            dbContext,
            $"SELECT COUNT(*) FROM {ProductTableName} WHERE [Embedding] IS NOT NULL;",
            cancellationToken);
        if (count < MinimumVectorCount)
        {
            throw new InvalidOperationException(
                $"The net11 schema has {count} non-null product embeddings; " +
                $"at least {MinimumVectorCount} are required before creating the vector index.");
        }
    }

    private static async Task<bool> HasVectorIndexAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var count = await ExecuteScalarAsync(
            dbContext,
            $"""
            SELECT COUNT(*)
            FROM sys.vector_indexes AS vectorIndex
            INNER JOIN sys.indexes AS indexMetadata
                ON vectorIndex.object_id = indexMetadata.object_id
                AND vectorIndex.index_id = indexMetadata.index_id
            WHERE vectorIndex.object_id = OBJECT_ID(N'{ProductTableName}')
                AND indexMetadata.name = N'{VectorIndexName}';
            """,
            cancellationToken);
        return count == 1;
    }

    private static async Task WaitForFullTextPopulationAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < deadline)
        {
            var (populationStatus, itemCount) = await GetFullTextStatusAsync(dbContext, cancellationToken);
            if (populationStatus == 0 && itemCount >= CatalogFixtureRepository.ExpectedProductCount)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
        }

        throw new TimeoutException(
            $"Full-Text catalog '{FullTextCatalogName}' did not finish indexing " +
            $"{CatalogFixtureRepository.ExpectedProductCount} products within five minutes.");
    }

    private static async Task<(int PopulationStatus, int ItemCount)> GetFullTextStatusAsync(
        DemoDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var closeConnection = connection.State != ConnectionState.Open;
        if (closeConnection)
        {
            await dbContext.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                SELECT
                    CAST(FULLTEXTCATALOGPROPERTY(N'{FullTextCatalogName}', N'PopulateStatus') AS int),
                    CAST(FULLTEXTCATALOGPROPERTY(N'{FullTextCatalogName}', N'ItemCount') AS int);
                """;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)
                || reader.IsDBNull(0)
                || reader.IsDBNull(1))
            {
                throw new InvalidOperationException(
                    $"Full-Text catalog '{FullTextCatalogName}' is unavailable or has no status.");
            }

            return (reader.GetInt32(0), reader.GetInt32(1));
        }
        finally
        {
            if (closeConnection)
            {
                await dbContext.Database.CloseConnectionAsync();
            }
        }
    }

    private static async Task<int> ExecuteScalarAsync(
        DemoDbContext dbContext,
        string commandText,
        CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        var closeConnection = connection.State != ConnectionState.Open;
        if (closeConnection)
        {
            await dbContext.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = commandText;
            var result = await command.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result, CultureInfo.InvariantCulture);
        }
        finally
        {
            if (closeConnection)
            {
                await dbContext.Database.CloseConnectionAsync();
            }
        }
    }

    private sealed record DatabaseCounts(
        int Categories,
        int Products,
        int PhysicalProducts,
        int DigitalProducts,
        int Reviews,
        int Manifests)
    {
        public bool IsEmpty
            => Categories == 0
                && Products == 0
                && PhysicalProducts == 0
                && DigitalProducts == 0
                && Reviews == 0
                && Manifests == 0;
    }

}
