using Archery.Data.EF.Entities;
using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Event;
using Archery.Domain.Model.Player;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class EventRepositoryTests : RepositoryTestsBase
{
    #region Private Members

    private static readonly (int Id, DateTime Date, string Name)[] ExpectedEvents =
    [
        (1, new DateTime(2026, 11, 28, 14, 0, 0), "Novemberturnier Linz"),
        (2, new DateTime(2026, 12, 4, 10, 0, 0), "Adventschiessen Freistadt")
    ];

    #endregion

    #region Private Properties

    private EventRepository Repository => new(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task Create_DatabaseError_RollsBackTrailPlayersAndEvent()
    {
        await Context.Database.OpenConnectionAsync();
        await Context.Database.ExecuteSqlRawAsync("SET SESSION sql_mode = 'STRICT_ALL_TABLES';");
        var input = CreateEventInput();
        input.Name = new string('x', 101);
        input.Players = [new PlayerAddable { FirstName = "New", LastName = "Player", NickName = "NewPlayer" }];

        await Assert.ThrowsAsync<DbUpdateException>(() => Repository.AddAsync(input, CancellationToken.None));

        await AssertOriginalEventsAsync();
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(7, await Context.Players.CountAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_DuplicatePlayersInRequest_ThrowsAndRollsBack(bool sameNickname)
    {
        var input = CreateEventInput();
        input.Players =
        [
            new PlayerAddable { FirstName = "First", LastName = "Player", NickName = "Unique1", Email = "unique1@example.com" },
            new PlayerAddable { FirstName = "Second", LastName = "Player", NickName = sameNickname ? "Unique1" : "Unique2", Email = sameNickname ? "unique2@example.com" : "unique1@example.com" }
        ];

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(input, CancellationToken.None));

        await AssertOriginalEventsAsync();
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(7, await Context.Players.CountAsync());
    }

    [Theory]
    [InlineData("RobinH", "new@example.com")]
    [InlineData("NewPlayer", "anna.huber@example.com")]
    public async Task Create_ExistingPlayerNicknameOrEmail_ThrowsAndRollsBack(string nickName, string email)
    {
        var input = CreateEventInput();
        input.Players = [new PlayerAddable { FirstName = "New", LastName = "Player", NickName = nickName, Email = email }];

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(input, CancellationToken.None));

        await AssertOriginalEventsAsync();
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(7, await Context.Players.CountAsync());
    }

    [Fact]
    public async Task Create_WithoutPlayers_ThrowsAndLeavesDataUnchanged()
    {
        var input = CreateEventInput();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(input, CancellationToken.None));

        Assert.Contains("only be created with players", exception.Message);
        await AssertOriginalEventsAsync();
        Assert.Equal(10, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(7, await Context.Players.CountAsync());
    }

    [Fact]
    public async Task Create_WithPlayers_PersistsNewPlayersTrailEventAndLinks()
    {
        var input = CreateEventInput();
        input.Players =
        [
            new PlayerAddable { FirstName = "New", LastName = "Player", NickName = "NewPlayer1", Email = "new1@example.com" },
            new PlayerAddable { FirstName = "Another", LastName = "Player", NickName = "NewPlayer2", Email = null },
            new PlayerAddable { FirstName = "Third", LastName = "Player", NickName = "NewPlayer3", Email = null }
        ];

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 2);
        Assert.Equal((input.Date, input.Name), (created.Date, created.Name));
        Context.ChangeTracker.Clear();

        var persistedEvent = await Context.Events.AsNoTracking().SingleAsync(item => item.Id == created.Id);
        Assert.Equal((input.Date, input.Name), (persistedEvent.Date, persistedEvent.Name));
        Assert.True(persistedEvent.ArcheryTrailId > 10);
        var trail = await Context.ArcheryTrails.AsNoTracking().SingleAsync(item => item.Id == persistedEvent.ArcheryTrailId);
        var inputTrail = Assert.IsType<ArcheryTrailAddable>(input.ArcheryTrail);
        Assert.Equal((inputTrail.Name, inputTrail.Location, inputTrail.PostalCode, inputTrail.AnimalCount),
            (trail.Name, trail.Location, trail.PostalCode, trail.AnimalCount));
        var playerEvents = await Context.PlayerEvents.AsNoTracking().Where(item => item.EventId == created.Id).ToListAsync();
        Assert.Equal(3, playerEvents.Count);
        var playerIds = playerEvents.Select(item => item.PlayerId).ToArray();
        Assert.All(playerIds, id => Assert.True(id > 7));
        Assert.Equal(3, playerIds.Distinct().Count());
        var players = await Context.Players.AsNoTracking().Where(item => playerIds.Contains(item.Id)).OrderBy(item => item.NickName).ToListAsync();
        Assert.Equal(input.Players.OrderBy(item => item.NickName).Select(item => (item.FirstName, item.LastName, item.NickName, item.Email)),
            players.Select(item => (item.FirstName, item.LastName, item.NickName, item.Email)));
        Assert.Equal(11, await Context.ArcheryTrails.CountAsync());
        Assert.Equal(10, await Context.Players.CountAsync());
        Assert.Equal(12, await Context.PlayerEvents.CountAsync());
    }

    [Fact]
    public async Task Delete_EventWithParticipants_CascadesOnlyItsParticipantsAndScores()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);

        Context.ChangeTracker.Clear();
        var events = await Context.Events.AsNoTracking().ToListAsync();
        Assert.Equal(new[] { ExpectedEvents[1] }, events.Select(item => (item.Id, item.Date, item.Name)).ToArray());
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
    public async Task GetAll_ReturnsOnlyEventsCreatedByRequestedUser()
    {
        var firstUser = new ApplicationUser { UserName = "first@example.com" };
        var secondUser = new ApplicationUser { UserName = "second@example.com" };
        var userWithoutEvents = new ApplicationUser { UserName = "empty@example.com" };
        Context.Users.AddRange(firstUser, secondUser, userWithoutEvents);

        var originalEvents = await Context.Events.OrderBy(item => item.Id).ToArrayAsync();
        originalEvents[0].CreatedByUser = firstUser;
        originalEvents[1].CreatedByUser = secondUser;
        var anotherEvent = new Event
        {
            ArcheryTrailId = 1,
            CreatedByUser = firstUser,
            Date = new DateTime(2027, 1, 2),
            Name = "Another event"
        };
        Context.Events.AddRange(anotherEvent, new Event
        {
            ArcheryTrailId = 1,
            Date = new DateTime(2027, 1, 3),
            Name = "Event without owner"
        });
        await Context.SaveChangesAsync();
        var firstUserId = firstUser.Id;
        var secondUserId = secondUser.Id;
        var emptyUserId = userWithoutEvents.Id;
        var anotherEventValues = (anotherEvent.Id, anotherEvent.Date, anotherEvent.Name);
        Context.ChangeTracker.Clear();

        var firstEvents = await Repository.GetAllAsync(firstUserId, CancellationToken.None);
        var secondEvents = await Repository.GetAllAsync(secondUserId, CancellationToken.None);
        var emptyEvents = await Repository.GetAllAsync(emptyUserId, CancellationToken.None);
        var unknownUserEvents = await Repository.GetAllAsync(int.MaxValue, CancellationToken.None);

        Assert.Equal(new[] { ExpectedEvents[0], anotherEventValues }, firstEvents.OrderBy(item => item.Id).Select(ToValues).ToArray());
        Assert.Equal(new[] { ExpectedEvents[1] }, secondEvents.Select(ToValues).ToArray());
        Assert.Empty(emptyEvents);
        Assert.Empty(unknownUserEvents);
    }

    [Theory]
    [InlineData(1, new int[] { 1, 2, 3, 4, 7 })]
    [InlineData(2, new int[] { 1, 2, 3, 5 })]
    public async Task GetById_ExistingId_ReturnsEventWithTrailAndPlayers(int id, int[] playerIds)
    {
        var result = await Repository.GetByIdAsync(id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(ExpectedEvents.Single(item => item.Id == id), (result.Id, result.Date, result.Name));
        Assert.Equal(id, result.ArcheryTrail.Id);
        Assert.Equal(playerIds, result.Players.Select(player => player.Id).Order().ToArray());

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(id, json.RootElement.GetProperty("archeryTrail").GetProperty("id").GetInt32());
        Assert.Equal(playerIds, json.RootElement.GetProperty("players").EnumerateArray()
            .Select(player => player.GetProperty("id").GetInt32()).Order().ToArray());
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        Assert.Null(await Repository.GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Update_PersistsAllFieldsAndLeavesOtherEventsUnchanged()
    {
        var input = new EventChangeable { Id = 1, Date = new DateTime(2027, 1, 2, 10, 0, 0), Name = "Updated Event" };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Events.AsNoTracking().SingleAsync(item => item.Id == input.Id);
        Assert.Equal(ToValues(input), (persisted.Id, persisted.Date, persisted.Name));
        Assert.Equal(1, persisted.ArcheryTrailId);
        var otherEvent = await Repository.GetByIdAsync(2, CancellationToken.None);
        Assert.NotNull(otherEvent);
        Assert.Equal(ExpectedEvents[1], (otherEvent.Id, otherEvent.Date, otherEvent.Name));
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Fact]
    public async Task Update_UnknownEvent_ThrowsAndLeavesEventsUnchanged()
    {
        var input = new EventChangeable { Id = 999, Date = new DateTime(2027, 1, 2), Name = "Updated Event" };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalEventsAsync();
    }

    #endregion

    #region Private Methods

    private static EventAddable CreateEventInput() => new()
    {
        ArcheryTrail = new ArcheryTrailAddable { Name = "New Trail", Location = "Linz", PostalCode = "4020", AnimalCount = 30 },
        Date = new DateTime(2027, 1, 2, 10, 0, 0),
        Name = "Test Event"
    };

    private static (int Id, DateTime Date, string Name) ToValues(EventChangeable item)
        => (item.Id, item.Date, item.Name);

    private async Task AssertOriginalEventsAsync()
    {
        Context.ChangeTracker.Clear();
        var events = await Context.Events.AsNoTracking().OrderBy(item => item.Id).ToListAsync();
        Assert.Equal(ExpectedEvents, events.Select(item => (item.Id, item.Date, item.Name)).ToArray());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    #endregion
}