using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Demo.Net11.Data;

public sealed class DemoDbContextDesignTimeFactory : IDesignTimeDbContextFactory<DemoDbContext>
{
    public DemoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__demo")
            ?? "Server=localhost;Database=demo;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<DemoDbContext>();
        DemoDbContextConfiguration.Configure(options, connectionString);

        return new DemoDbContext(options.Options);
    }
}
