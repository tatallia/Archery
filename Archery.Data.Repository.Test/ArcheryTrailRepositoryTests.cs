using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Domain.Model.ArcheryTrail;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System.Text.Json;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class ArcheryTrailRepositoryTests : IAsyncLifetime
{
    #region Private Members

    private static readonly (int Id, string Name, string Location, string PostalCode, int AnimalCount)[] ExpectedTrails =
    [
        (1, "Wildpark-Parcours", "Linz", "4020", 30),
        (2, "Muehlviertler Bogenwald", "Freistadt", "4240", 24),
        (3, "Traun-Auen Parcours", "Wels", "4600", 28),
        (4, "Ennsleiten Trail", "Steyr", "4400", 20),
        (5, "Gaisberg Parcours", "Salzburg", "5020", 30),
        (6, "Schlossberg Trail", "Graz", "8010", 26),
        (7, "Nordkette Bogenpfad", "Innsbruck", "6020", 22),
        (8, "Woerthersee Parcours", "Klagenfurt", "9020", 30),
        (9, "Steinfeld Trail", "Wiener Neustadt", "2700", 18),
        (10, "Traisental Parcours", "St. Poelten", "3100", 25)
    ];

    private ArcheryContext? context;

    #endregion

    #region Public Properties

    public static IEnumerable<object[]> TrailData => ExpectedTrails.Select(trail => new object[]
    {
        trail.Id, trail.Name, trail.Location, trail.PostalCode, trail.AnimalCount
    });

    #endregion

    #region Private Properties

    private ArcheryContext Context => context
            ?? throw new InvalidOperationException("The test database has not been initialized.");

    private IArcheryTrailRepository Repository => new ArcheryTrailRepository(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task Create_PersistsAllFieldsAndGeneratesId()
    {
        var input = new ArcheryTrailAddable
        {
            Name = "Testparcours",
            Location = "Baden",
            PostalCode = "2500",
            AnimalCount = 32
        };

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 10);
        var expected = (created.Id, input.Name, input.Location, input.PostalCode, input.AnimalCount);
        Assert.Equal(expected, ToValues(created));
        Context.ChangeTracker.Clear();
        var persisted = await Context.ArcheryTrails.AsNoTracking().SingleAsync(trail => trail.Id == created.Id);
        Assert.Equal(expected, (persisted.Id, persisted.Name, persisted.Location, persisted.PostalCode, persisted.AnimalCount));
        Assert.Equal(11, await Context.ArcheryTrails.CountAsync());
        var originalTrails = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedTrails, originalTrails.Where(trail => trail.Id != created.Id)
            .OrderBy(trail => trail.Id).Select(ToValues).ToArray());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Delete_TrailUsedByEvent_ThrowsAndLeavesDataUnchanged(int id)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => Repository.DeleteAsync(id, CancellationToken.None));

        await AssertOriginalTrailsAsync();
        Assert.Equal(2, await Context.Events.CountAsync());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Targets.CountAsync());
    }

    [Fact]
    public async Task Delete_TrailWithoutEvents_RemovesOnlyRequestedTrail()
    {
        await Repository.DeleteAsync(3, CancellationToken.None);

        Context.ChangeTracker.Clear();
        Assert.False(await Context.ArcheryTrails.AnyAsync(trail => trail.Id == 3));
        var remaining = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedTrails.Where(trail => trail.Id != 3).ToArray(),
            remaining.OrderBy(trail => trail.Id).Select(ToValues).ToArray());
        Assert.Equal(2, await Context.Events.CountAsync());
    }

    [Fact]
    public async Task Delete_UnknownId_ThrowsAndLeavesDataUnchanged()
    {
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => Repository.DeleteAsync(999, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalTrailsAsync();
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

    [Fact]
    public async Task Initialize_LoadsCompleteSqlDataset()
    {
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(7, await Context.Players.CountAsync());
        Assert.Equal(2, await Context.Events.CountAsync());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Targets.CountAsync());
    }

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

    [Fact]
    public async Task LoadAll_ReturnsAllTrailsWithEveryFieldFromSql()
    {
        var trails = await Repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(ExpectedTrails, trails.OrderBy(trail => trail.Id).Select(ToValues).ToArray());
    }

    [Theory]
    [MemberData(nameof(TrailData))]
    public async Task LoadByPrimaryKey_ExistingId_ReturnsTrailFromSql(
        int id, string name, string location, string postalCode, int animalCount)
    {
        var trail = await Repository.GetByIdAsync(id, CancellationToken.None);

        Assert.NotNull(trail);
        Assert.Equal((id, name, location, postalCode, animalCount), ToValues(trail));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(999)]
    public async Task LoadByPrimaryKey_UnknownId_ReturnsNull(int id)
    {
        var trail = await Repository.GetByIdAsync(id, CancellationToken.None);

        Assert.Null(trail);
    }

    [Fact]
    public async Task Update_ExistingTrail_PersistsAllFieldsWithoutChangingOtherTrails()
    {
        var input = new ArcheryTrailChangeable
        {
            Id = 3,
            Name = "Neuer Parcoursname",
            Location = "Baden",
            PostalCode = "2500",
            AnimalCount = 32
        };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        Context.ChangeTracker.Clear();
        var persisted = await Context.ArcheryTrails.AsNoTracking().SingleAsync(trail => trail.Id == input.Id);
        Assert.Equal(ToValues(input), (persisted.Id, persisted.Name, persisted.Location, persisted.PostalCode, persisted.AnimalCount));
        var trails = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(10, trails.Count);
        Assert.Equal(ExpectedTrails.Where(trail => trail.Id != input.Id).ToArray(),
            trails.Where(trail => trail.Id != input.Id).OrderBy(trail => trail.Id).Select(ToValues).ToArray());
    }

    [Fact]
    public async Task Update_UnknownId_ThrowsAndLeavesDataUnchanged()
    {
        var input = new ArcheryTrailChangeable
        {
            Id = 999,
            Name = "Unbekannter Parcours",
            Location = "Baden",
            PostalCode = "2500",
            AnimalCount = 32
        };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => Repository.UpdateAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalTrailsAsync();
    }

    #endregion

    #region Private Methods

    private static (int Id, string Name, string Location, string PostalCode, int AnimalCount) ToValues(
        ArcheryTrailChangeable trail) => (trail.Id, trail.Name, trail.Location, trail.PostalCode, trail.AnimalCount);

    private async Task AssertOriginalTrailsAsync()
    {
        Context.ChangeTracker.Clear();
        var trails = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedTrails, trails.OrderBy(trail => trail.Id).Select(ToValues).ToArray());
    }

    #endregion
}