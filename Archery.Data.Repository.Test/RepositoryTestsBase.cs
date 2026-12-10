using Archery.Data.EF;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System.Text.Json;

namespace Archery.Data.Repository.Test;

public abstract class RepositoryTestsBase : IAsyncLifetime
{
    private ArcheryContext? context;

    protected ArcheryContext Context => context
        ?? throw new InvalidOperationException("The test database has not been initialized.");

    public async Task InitializeAsync()
    {
        using var settings = JsonDocument.Parse(await File.ReadAllTextAsync(
            Path.Combine(AppContext.BaseDirectory, "testsettings.json")));
        var connectionString = settings.RootElement.GetProperty("ConnectionStrings")
            .GetProperty(nameof(ArcheryContext)).GetString()
            ?? throw new InvalidOperationException("The ArcheryContext test connection string is missing.");

        var databaseName = $"archery_repository_test_{Guid.NewGuid():N}";
        var connection = new MySqlConnectionStringBuilder(connectionString)
        {
            Database = databaseName,
            Pooling = false
        };
        var sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "SQL", "Testdata.sql"));
        const string databaseSelection = "USE archery;";
        if (!sql.Contains(databaseSelection, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Testdata.sql must contain the expected database selection: USE archery;");
        }

        // The script truncates tables, so it must only target this test's isolated database.
        sql = sql.Replace(databaseSelection, $"USE `{databaseName}`;", StringComparison.Ordinal);
        var options = new DbContextOptionsBuilder<ArcheryContext>()
            .UseMySql(connection.ConnectionString, ServerVersion.AutoDetect(connection.ConnectionString))
            .UseSnakeCaseNamingConvention()
            .Options;
        context = new ArcheryContext(options);

        try
        {
            await Context.Database.MigrateAsync();
            await Context.Database.ExecuteSqlRawAsync(sql);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (context is not null)
        {
            try
            {
                await context.Database.EnsureDeletedAsync();
            }
            finally
            {
                await context.DisposeAsync();
                context = null;
            }
        }
    }
}
