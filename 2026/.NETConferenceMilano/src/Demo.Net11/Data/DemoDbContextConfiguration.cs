using Microsoft.EntityFrameworkCore;

namespace Demo.Net11.Data;

public static class DemoDbContextConfiguration
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseSqlServer(connectionString, sqlServer =>
            sqlServer
                .MigrationsHistoryTable("__EFMigrationsHistory", "net11")
                .UseCompatibilityLevel(170)
                .EnableRetryOnFailure());
    }
}
