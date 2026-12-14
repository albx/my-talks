using Microsoft.EntityFrameworkCore;

namespace Demo.Net10.Data;

public static class DemoDbContextConfiguration
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseSqlServer(connectionString, sqlServer =>
            sqlServer
                .MigrationsHistoryTable("__EFMigrationsHistory", "net10")
                .UseCompatibilityLevel(170)
                .EnableRetryOnFailure());
    }
}
