using CommunityToolkit.Aspire.OllamaSharp;
using Demo.Data;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OllamaSharp;

var fixtureDirectory = Environment.GetEnvironmentVariable("DemoDataFixtureDirectory")
    ?? Path.Combine(AppContext.BaseDirectory, "Fixtures");

if (args is ["--validate"])
{
    var fixture = await CatalogFixtureRepository.LoadCompleteAsync(fixtureDirectory);
    Console.WriteLine(
        $"Validated fixture version {fixture.Manifest.DatasetVersion}: " +
        $"{fixture.Catalog.Categories.Count} categories, {fixture.Catalog.Products.Count} products, " +
        $"{fixture.Catalog.Reviews.Count} reviews, {fixture.Catalog.Queries.Count} queries, " +
        $"{fixture.Manifest.Dimensions}-dimension embeddings.");
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.AddOllamaApiClient("ollama-embeddings")
    .AddEmbeddingGenerator();

using var host = builder.Build();
var generator = host.Services.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
var modelName = host.Services.GetRequiredService<IOllamaApiClient>().SelectedModel;
if (string.IsNullOrWhiteSpace(modelName))
{
    throw new InvalidOperationException("The Aspire 'ollama-embeddings' reference has no model configured.");
}

var manifest = await CatalogFixtureRepository.GenerateEmbeddingsAsync(
    fixtureDirectory,
    modelName,
    "ollama",
    generator);

Console.WriteLine(
    $"Generated {manifest.ProductCount} product vectors and {manifest.QueryCount} query vectors " +
    $"at {manifest.Dimensions} dimensions.");
