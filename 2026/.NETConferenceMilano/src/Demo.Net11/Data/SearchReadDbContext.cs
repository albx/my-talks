using Microsoft.Data.SqlTypes;
using Microsoft.EntityFrameworkCore;

namespace Demo.Net11.Data;

public sealed class SearchReadDbContext(DbContextOptions<SearchReadDbContext> options)
    : DbContext(options)
{
    public DbSet<SearchProduct> Products => Set<SearchProduct>();

    public DbSet<SearchCategory> Categories => Set<SearchCategory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("net11");
        modelBuilder.HasFullTextCatalog("net11_catalog");

        modelBuilder.Entity<SearchProduct>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(product => product.Id).HasName("PK_Products");
            entity.Property(product => product.Code)
                .HasColumnName("ProductInfo_Code")
                .HasMaxLength(40);
            entity.Property(product => product.Name).HasMaxLength(200);
            entity.Property(product => product.Description).HasMaxLength(4000);
            entity.HasFullTextIndex(product => new { product.Name, product.Description })
                .UseKeyIndex("PK_Products")
                .UseCatalog("net11_catalog");
            entity.Property(product => product.Embedding).HasColumnType("vector(1536)");
#pragma warning disable EF9105
            entity.HasVectorIndex(product => product.Embedding, "IX_Products_Embedding")
                .HasMetric("cosine")
                .HasType("DiskANN");
#pragma warning restore EF9105

            entity.HasOne(product => product.Category)
                .WithMany()
                .HasForeignKey(product => product.CategoryId);
        });

        modelBuilder.Entity<SearchCategory>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(category => category.Id).HasName("PK_Categories");
            entity.Property(category => category.Name).HasMaxLength(120);
        });
    }
}

public sealed class SearchProduct
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public SearchCategory Category { get; set; } = null!;

    public SqlVector<float> Embedding { get; set; }
}

public sealed class SearchCategory
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
