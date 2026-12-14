namespace Demo.Data;

public sealed record CatalogFixture
{
    public int Version { get; init; }

    public List<CategoryFixture> Categories { get; init; } = [];

    public List<ProductFixture> Products { get; init; } = [];

    public List<ProductReviewFixture> Reviews { get; init; } = [];

    public List<PreparedQueryFixture> Queries { get; init; } = [];
}

public sealed record CategoryFixture(int Id, string Name);

public sealed record ProductFixture
{
    public string Code { get; init; } = string.Empty;

    public int CategoryId { get; init; }

    public string Type { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public int PriceCents { get; init; }

    public string Brand { get; init; } = string.Empty;

    public int? WeightGrams { get; init; }

    public ProductSpecificationsFixture Specifications { get; init; } = new();

    public bool IsCurated { get; init; }

    public int? InventoryQuantity { get; init; }

    public string? DownloadFormat { get; init; }

    public long? FileSizeBytes { get; init; }

    public decimal Price => PriceCents / 100m;
}

public sealed record ProductSpecificationsFixture
{
    public string Material { get; init; } = string.Empty;

    public ProductDimensionsFixture Dimensions { get; init; } = new();

    public string? CareInstructions { get; init; }
}

public sealed record ProductDimensionsFixture
{
    public decimal LengthCentimeters { get; init; }

    public decimal WidthCentimeters { get; init; }

    public decimal HeightCentimeters { get; init; }
}

public sealed record ProductReviewFixture
{
    public int Sequence { get; init; }

    public string ProductCode { get; init; } = string.Empty;

    public int Rating { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; init; }
}

public sealed record PreparedQueryFixture
{
    public string Id { get; init; } = string.Empty;

    public string Text { get; init; } = string.Empty;

    public List<string> ExpectedProductCodes { get; init; } = [];
}

public sealed record EmbeddingFixtureManifest
{
    public int DatasetVersion { get; init; }

    public string ModelName { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public int Dimensions { get; init; }

    public int CategoryCount { get; init; }

    public int CuratedProductCount { get; init; }

    public int ProductCount { get; init; }

    public int ReviewCount { get; init; }

    public int QueryCount { get; init; }

}

public sealed record ProductTagsFixture
{
    public int DatasetVersion { get; init; }

    public Dictionary<string, List<string>> TagsByProductCode { get; init; } = [];
}

public sealed record CompleteCatalogFixture(
    CatalogFixture Catalog,
    EmbeddingFixtureManifest Manifest,
    ProductTagsFixture Tags,
    IReadOnlyList<float[]> ProductEmbeddings,
    IReadOnlyList<float[]> QueryEmbeddings);
