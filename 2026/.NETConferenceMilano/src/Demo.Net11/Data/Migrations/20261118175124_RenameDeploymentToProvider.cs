using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net11.Data.Migrations;

/// <inheritdoc />
public partial class _20261118175124_RenameDeploymentToProvider : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "DeploymentName",
            schema: "net11",
            table: "DemoSeedManifest",
            newName: "Provider");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameColumn(
            name: "Provider",
            schema: "net11",
            table: "DemoSeedManifest",
            newName: "DeploymentName");
    }
}
