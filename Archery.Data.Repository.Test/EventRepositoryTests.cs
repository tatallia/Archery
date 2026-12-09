using Archery.Domain.Model.Event;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class EventRepositoryTests : RepositoryTestsBase
{
    #region Private Members

    private static readonly (int Id, int ArcheryTrailId, DateTime Date, string Name)[] ExpectedEvents =
    [
        (1, 1, new DateTime(2026, 11, 28, 14, 0, 0), "Novemberturnier Linz"),
        (2, 2, new DateTime(2026, 12, 4, 10, 0, 0), "Adventschiessen Freistadt")
    ];

    #endregion

    #region Private Properties

    private EventRepository Repository => new(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task Create_PersistsAllFieldsAndGeneratesId()
    {
        var input = new EventAddable { ArcheryTrailId = 3, Date = new DateTime(2027, 1, 2, 10, 0, 0), Name = "Test Event" };

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 2);
        var expected = (created.Id, input.ArcheryTrailId, input.Date, input.Name);
        Assert.Equal(expected, ToValues(created));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Events.AsNoTracking().SingleAsync(item => item.Id == created.Id);
        Assert.Equal(expected, (persisted.Id, persisted.ArcheryTrailId, persisted.Date, persisted.Name));
        var events = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedEvents, events.Where(item => item.Id != created.Id).OrderBy(item => item.Id).Select(ToValues).ToArray());
    }

    [Fact]
    public async Task Create_UnknownTrail_ThrowsAndLeavesEventsUnchanged()
    {
        var input = new EventAddable { ArcheryTrailId = 999, Date = DateTime.Today, Name = "Test Event" };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.AddAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalEventsAsync();
    }

    [Fact]
    public async Task Create_WithPlayers_PersistsEventAndPlayerEvents()
    {
        var input = new EventAddable
        {
            ArcheryTrailId = 3,
            Date = new DateTime(2027, 1, 2, 10, 0, 0),
            Name = "Test Event",
            PlayerIds = [1, 2, 6]
        };

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 2);
        Assert.Equal([1, 2, 6], [.. created.PlayerIds.Order()]);

        Context.ChangeTracker.Clear();

        var persistedEvent = await Context.Events
            .AsNoTracking()
            .SingleAsync(item => item.Id == created.Id);

        Assert.Equal(3, persistedEvent.ArcheryTrailId);
        Assert.Equal(input.Name, persistedEvent.Name);
        Assert.Equal(input.Date, persistedEvent.Date);

        var playerEvents = await Context.PlayerEvents
            .AsNoTracking()
            .Where(item => item.EventId == created.Id)
            .OrderBy(item => item.PlayerId)
            .ToListAsync();

        Assert.Equal([1, 2, 6], [.. playerEvents.Select(item => item.PlayerId)]);
        Assert.All(playerEvents, item => Assert.Equal(created.Id, item.EventId));
    }

    [Fact]
    public async Task Delete_EventWithParticipants_CascadesOnlyItsParticipantsAndScores()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);

        Context.ChangeTracker.Clear();
        var events = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(new[] { ExpectedEvents[1] }, events.Select(ToValues).ToArray());
        var playerEventIds = await Context.PlayerEvents.OrderBy(item => item.Id).Select(item => item.Id).ToArrayAsync();
        Assert.Equal([6, 7, 8, 9], playerEventIds);
        Assert.Equal(96, await Context.Scores.CountAsync());
        Assert.All(await Context.Scores.Select(score => score.PlayerEventId).ToArrayAsync(), id => Assert.InRange(id, 6, 9));
        Assert.Equal(7, await Context.Players.CountAsync());
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
    }

    [Fact]
    public async Task Delete_UnknownId_ThrowsAndLeavesEventsUnchanged()
    {
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.DeleteAsync(999, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalEventsAsync();
    }

    [Fact]
    public async Task GetAll_ReturnsAllEventsWithEveryField()
    {
        var events = await Repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(ExpectedEvents, events.OrderBy(item => item.Id).Select(ToValues).ToArray());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task GetById_ExistingId_ReturnsEvent(int id)
    {
        var result = await Repository.GetByIdAsync(id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(ExpectedEvents.Single(item => item.Id == id), ToValues(result));
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        Assert.Null(await Repository.GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Update_PersistsAllFieldsAndLeavesOtherEventsUnchanged()
    {
        var input = new EventChangeable { Id = 1, ArcheryTrailId = 3, Date = new DateTime(2027, 1, 2, 10, 0, 0), Name = "Updated Event" };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Events.AsNoTracking().SingleAsync(item => item.Id == input.Id);
        Assert.Equal(ToValues(input), (persisted.Id, persisted.ArcheryTrailId, persisted.Date, persisted.Name));
        Assert.Equal(ExpectedEvents[1], ToValues((await Repository.GetByIdAsync(2, CancellationToken.None))!));
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Theory]
    [InlineData(999, 1)]
    [InlineData(1, 999)]
    public async Task Update_UnknownEventOrTrail_ThrowsAndLeavesEventsUnchanged(int id, int trailId)
    {
        var input = new EventChangeable { Id = id, ArcheryTrailId = trailId, Date = DateTime.Today, Name = "Updated Event" };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalEventsAsync();
    }

    #endregion

    #region Private Methods

    private static (int Id, int ArcheryTrailId, DateTime Date, string Name) ToValues(EventChangeable item)
        => (item.Id, item.ArcheryTrailId, item.Date, item.Name);

    private async Task AssertOriginalEventsAsync()
    {
        Context.ChangeTracker.Clear();
        var events = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedEvents, events.OrderBy(item => item.Id).Select(ToValues).ToArray());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    #endregion
}