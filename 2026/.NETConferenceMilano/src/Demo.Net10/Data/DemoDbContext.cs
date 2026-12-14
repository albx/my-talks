using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Demo.Net10.Data;

public sealed class DemoDbContext(DbContextOptions<DemoDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<PhysicalProduct> PhysicalProducts => Set<PhysicalProduct>();

    public DbSet<DigitalProduct> DigitalProducts => Set<DigitalProduct>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<ProductReview> ProductReviews => Set<ProductReview>();

    public DbSet<DemoSeedManifest> DemoSeedManifests => Set<DemoSeedManifest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("net10");

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(category => category.Id).HasName("PK_Categories");
            entity.Property(category => category.Name).HasMaxLength(120).IsRequired();
            entity.HasIndex(category => category.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.UseTptMappingStrategy();
            entity.ToTable("Products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Id).ValueGeneratedOnAdd();

            entity.Property(product => product.ProductCode)
                .HasMaxLength(40)
                .IsRequired();

            entity.HasIndex(product => product.ProductCode)
                .IsUnique()
                .HasDatabaseName("UX_Products_ProductCode");

            entity.Property(product => product.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(product => product.Description)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(product => product.Price).HasPrecision(18, 2);

            entity.Property(product => product.Brand).IsRequired();
            entity.HasIndex(product => product.Brand)
                .HasDatabaseName("IX_Products_Brand");

            entity.Property(product => product.Specifications)
                .HasConversion(
                    specifications => JsonSerializer.Serialize(specifications),
                    json => DeserializeSpecifications(json))
                .HasColumnType("json");

            entity.PrimitiveCollection(product => product.Tags)
                .HasColumnType("json")
                .ElementType()
                .IsRequired();

            entity.Property(product => product.Embedding).HasColumnType("vector(1536)");

            entity.HasOne(product => product.Category)
                .WithMany(category => category.Products)
                .HasForeignKey(product => product.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(product => product.CategoryId);
        });

        modelBuilder.Entity<PhysicalProduct>().ToTable("PhysicalProducts");
        modelBuilder.Entity<DigitalProduct>().ToTable("DigitalProducts");

        modelBuilder.Entity<ProductReview>(entity =>
        {
            entity.ToTable("ProductReviews");
            entity.HasKey(review => review.Id).HasName("PK_ProductReviews");
            entity.Property(review => review.Title).HasMaxLength(200).IsRequired();
            entity.Property(review => review.Body).HasMaxLength(2000).IsRequired();
            entity.HasIndex(review => review.ProductId);

            entity.HasOne(review => review.Product)
                .WithMany(product => product.Reviews)
                .HasForeignKey(review => review.ProductId);
        });

        modelBuilder.Entity<DemoSeedManifest>(entity =>
        {
            entity.ToTable("DemoSeedManifest");
            entity.HasKey(manifest => manifest.Id);
            entity.Property(manifest => manifest.Id).ValueGeneratedNever();
            entity.Property(manifest => manifest.ModelName).HasMaxLength(120).IsRequired();
            entity.Property(manifest => manifest.Provider).HasMaxLength(120).IsRequired();
        });
    }

    private static ProductSpecifications DeserializeSpecifications(string json)
        => JsonSerializer.Deserialize<ProductSpecifications>(json)
            ?? throw new InvalidOperationException("Product specifications JSON cannot be null.");
}
