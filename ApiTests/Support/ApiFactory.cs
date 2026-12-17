using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SCADAHMI_API.Data;

namespace ApiTests.Support;

/// <summary>
/// A test host backed by its own temporary SQLite database.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string databasePath = Path.Combine(
        Path.GetTempPath(),
        "scada-api-tests",
        $"{Guid.NewGuid():N}.db"
    );

    /// <summary>The SQLite file this host owns.</summary>
    public string DatabasePath => databasePath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    $"Data Source={databasePath};Pooling=False",
                // Keep the one-second device poller out of API tests so
                // snapshots and registry versions are deterministic.
                ["Polling:DataFileDevices:Enabled"] = "false"
            });
        });

        builder.ConfigureLogging(logging =>
        {
            logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);
            logging.AddFilter("Microsoft.EntityFrameworkCore.Migrations", LogLevel.Warning);
        });
    }

    /// <summary>Creates a scoped database context for assertions.</summary>
    public AppDbContext CreateDbContext(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<AppDbContext>();

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();

        if (File.Exists(databasePath))
        {
            File.Delete(databasePath);
        }
    }
}
