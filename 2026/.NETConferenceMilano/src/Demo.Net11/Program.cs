using Microsoft.Extensions.Hosting;
using Demo.Net11.Components;
using Demo.Net11.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

var connectionString = builder.Configuration.GetConnectionString("demo")
    ?? throw new InvalidOperationException("Connection string 'demo' is not configured.");
var fixtureDirectory = builder.Configuration["DemoData:FixtureDirectory"]
    ?? Path.Combine(AppContext.BaseDirectory, "Fixtures");

builder.Services.AddSingleton<QueryCommandInterceptor>();
builder.Services.AddDbContextFactory<DemoDbContext>((services, options) =>
{
    DemoDbContextConfiguration.Configure(options, connectionString);
    options.AddInterceptors(services.GetRequiredService<QueryCommandInterceptor>());
});
builder.Services.AddDbContextFactory<SearchReadDbContext>((services, options) =>
{
    options.UseSqlServer(connectionString, sqlServer =>
        sqlServer
            .UseCompatibilityLevel(170)
            .EnableRetryOnFailure());
    options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    options.AddInterceptors(services.GetRequiredService<QueryCommandInterceptor>());
});

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

await using (var startupScope = app.Services.CreateAsyncScope())
{
    var contextFactory = startupScope.ServiceProvider.GetRequiredService<IDbContextFactory<DemoDbContext>>();
    await CatalogSeeder.InitializeAsync(contextFactory, fixtureDirectory, app.Lifetime.ApplicationStopping);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();

app.Run();
