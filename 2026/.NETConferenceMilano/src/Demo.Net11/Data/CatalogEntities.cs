using Microsoft.Data.SqlTypes;

namespace Demo.Net11.Data;

public sealed record ProductInfo
{
    public string Code { get; init; } = string.Empty;
}

public sealed record ProductDetails
{
    public string Brand { get; init; } = string.Empty;

    public int? WeightGrams { get; init; }
}

public sealed record ProductDimensions
{
    public decimal LengthCentimeters { get; init; }

    public decimal WidthCentimeters { get; init; }

    public decimal HeightCentimeters { get; init; }
}

public sealed record ProductSpecifications
{
    public string Material { get; init; } = string.Empty;

    public ProductDimensions Dimensions { get; init; } = new();

    public string? CareInstructions { get; init; }
}

public abstract class Product
{
    public int Id { get; set; }

    public ProductInfo ProductInfo { get; set; } = new();

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public ProductDetails Details { get; set; } = new();

    public ProductSpecifications Specifications { get; set; } = new();

    public List<string> Tags { get; set; } = [];

    public SqlVector<float> Embedding { get; set; }

    public ICollection<ProductReview> Reviews { get; } = new List<ProductReview>();
}

public sealed class PhysicalProduct : Product
{
    public int InventoryQuantity { get; set; }
}

public sealed class DigitalProduct : Product
{
    public string DownloadFormat { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }
}

public sealed class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<Product> Products { get; } = new List<Product>();
}

public sealed class ProductReview
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int Rating { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }
}

public sealed class DemoSeedManifest
{
    public int Id { get; set; }

    public int DatasetVersion { get; set; }

    public string ModelName { get; set; } = string.Empty;

    public string Provider { get; set; } = string.Empty;

    public int EmbeddingDimensions { get; set; }

    public int CategoryCount { get; set; }

    public int ProductCount { get; set; }

    public int PhysicalProductCount { get; set; }

    public int DigitalProductCount { get; set; }

    public int ReviewCount { get; set; }
}
