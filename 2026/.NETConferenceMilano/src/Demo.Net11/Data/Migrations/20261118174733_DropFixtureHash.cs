using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net11.Data.Migrations;

/// <inheritdoc />
public partial class _20261118174733_DropFixtureHash : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "FixtureHash",
            schema: "net11",
            table: "DemoSeedManifest");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "FixtureHash",
            schema: "net11",
            table: "DemoSeedManifest",
            type: "nvarchar(64)",
            maxLength: 64,
            nullable: false,
            defaultValue: "");
    }
}
