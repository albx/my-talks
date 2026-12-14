using Demo.Net10.Data;
using Microsoft.EntityFrameworkCore;

var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__demo")
    ?? throw new InvalidOperationException("Connection string 'demo' is not configured.");

var options = new DbContextOptionsBuilder<DemoDbContext>();
DemoDbContextConfiguration.Configure(options, connectionString);

await using var dbContext = new DemoDbContext(options.Options);
await dbContext.Database.MigrateAsync();
