using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net11.Data.Migrations;

/// <inheritdoc />
public partial class _20261120204758_AddProductTags : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Tags",
            schema: "net11",
            table: "Products",
            type: "json",
            nullable: false,
            defaultValue: "[]");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Tags",
            schema: "net11",
            table: "Products");
    }
}
