using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net10.Data.Migrations
{
    /// <inheritdoc />
    public partial class DropFixtureHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FixtureHash",
                schema: "net10",
                table: "DemoSeedManifest");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FixtureHash",
                schema: "net10",
                table: "DemoSeedManifest",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");
        }
    }
}
