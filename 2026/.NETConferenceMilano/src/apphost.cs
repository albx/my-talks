#:package Aspire.Hosting.EntityFrameworkCore@17.0.0-preview.1.26567.5
#:package CommunityToolkit.Aspire.Hosting.Ollama@13.6.1
#:package CommunityToolkit.Aspire.Hosting.SqlServer.Extensions@13.6.1
#:sdk Aspire.AppHost.Sdk@17.0.0
#:property AspireUseCliBundle=true
#:package Aspire.Hosting.SqlServer@17.0.0

using Microsoft.Data.SqlClient;
using CommunityToolkit.Aspire.Hosting.Ollama;

var builder = DistributedApplication.CreateBuilder(args);

// var sqlServer = builder.AddSqlServer("sql")
//     .WithDockerfile(@"sqlserver")
//     .WithDataVolume("efcore11demo-sql-data")
//     .WithDbGate(dbgate => dbgate.WithExplicitStart());

// var database = sqlServer.AddDatabase("demo");
// database.OnResourceReady(async (_, _, cancellationToken) =>
// {
//     var connectionString = await sqlServer.Resource.GetConnectionStringAsync(cancellationToken)
//         ?? throw new InvalidOperationException("The SQL Server connection string is unavailable.");

//     await using var connection = new SqlConnection(connectionString);
//     await connection.OpenAsync(cancellationToken);

//     await using var command = connection.CreateCommand();
//     command.CommandText = """
//         IF ISNULL(FULLTEXTSERVICEPROPERTY('IsFullTextInstalled'), 0) <> 1
//             THROW 51000, 'SQL Server Full-Text Search is not installed.', 1;
//         """;
//     await command.ExecuteNonQueryAsync(cancellationToken);

//     command.CommandText = "ALTER DATABASE [demo] SET COMPATIBILITY_LEVEL = 170;";
//     await command.ExecuteNonQueryAsync(cancellationToken);

//     command.CommandText = """
//         USE [demo];
//         ALTER DATABASE SCOPED CONFIGURATION SET PREVIEW_FEATURES = ON;
//         """;
//     await command.ExecuteNonQueryAsync(cancellationToken);
// });

var database = builder.AddConnectionString("demo");

var demoNet11 = builder.AddProject("demo-net11", @"Demo.Net11\Demo.Net11.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var demoNet11Migrations = demoNet11.AddEFMigrations(
        "demo-net11-migrations",
        "Demo.Net11.Data.DemoDbContext")
    .RunDatabaseUpdateOnStart();

demoNet11.WaitForCompletion(demoNet11Migrations);

var demoNet10 = builder.AddProject("demo-net10", @"Demo.Net10\Demo.Net10.csproj")
    .WithReference(database)
    .WaitFor(database)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var demoNet10Migrations = builder.AddProject("demo-net10-migrations", @"Demo.Net10.Migrations\Demo.Net10.Migrations.csproj")
    .WithReference(database)
    .WaitFor(database);

demoNet10.WaitForCompletion(demoNet10Migrations);

if (string.Equals(
        builder.Configuration["LocalModel:EnableFixtureGenerator"],
        "true",
        StringComparison.OrdinalIgnoreCase))
{
    var fixtureDirectory = FindFixtureDirectory();
    var ollama = builder.AddOllama("ollama")
        .WithDataVolume("efcore11demo-ollama-data");
    var embeddingModel = ollama.AddModel("ollama-embeddings", "qwen3-embedding:4b");

    builder.AddProject(
            "demo-data-fixture-generator",
            @"Demo.Data.FixtureGenerator\Demo.Data.FixtureGenerator.csproj")
        .WithReference(embeddingModel)
        .WithEnvironment("DemoDataFixtureDirectory", fixtureDirectory)
        .WithExplicitStart();
}

builder.Build().Run();

static string FindFixtureDirectory()
{
    for (var directory = new DirectoryInfo(Environment.CurrentDirectory);
         directory is not null;
         directory = directory.Parent)
    {
        foreach (var relativePath in new[]
                 {
                     Path.Combine("Demo.Data", "Fixtures"),
                     Path.Combine("src", "Demo.Data", "Fixtures")
                 })
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(Path.Combine(candidate, "catalog.json")))
            {
                return candidate;
            }
        }
    }

    throw new DirectoryNotFoundException(
        "Could not locate src\\Demo.Data\\Fixtures\\catalog.json for the fixture generator.");
}