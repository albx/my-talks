using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net10.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoSeedManifest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DemoSeedManifest",
                schema: "net10",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    DatasetVersion = table.Column<int>(type: "int", nullable: false),
                    FixtureHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ModelName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    DeploymentName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    EmbeddingDimensions = table.Column<int>(type: "int", nullable: false),
                    CategoryCount = table.Column<int>(type: "int", nullable: false),
                    ProductCount = table.Column<int>(type: "int", nullable: false),
                    PhysicalProductCount = table.Column<int>(type: "int", nullable: false),
                    DigitalProductCount = table.Column<int>(type: "int", nullable: false),
                    ReviewCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoSeedManifest", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DemoSeedManifest",
                schema: "net10");
        }
    }
}
