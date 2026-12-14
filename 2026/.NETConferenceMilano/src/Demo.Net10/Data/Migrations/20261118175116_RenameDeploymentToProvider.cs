using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Demo.Net10.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameDeploymentToProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DeploymentName",
                schema: "net10",
                table: "DemoSeedManifest",
                newName: "Provider");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Provider",
                schema: "net10",
                table: "DemoSeedManifest",
                newName: "DeploymentName");
        }
    }
}
