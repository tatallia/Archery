using Archery.Domain.Model.PlayerEvent;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class PlayerEventRepositoryTests : RepositoryTestsBase
{
    #region Private Members

    private static readonly (int Id, int EventId, int PlayerId)[] ExpectedPlayerEvents =
    [
        (1, 1, 1), (2, 1, 2), (3, 1, 3), (4, 1, 4), (5, 1, 7),
        (6, 2, 1), (7, 2, 2), (8, 2, 3), (9, 2, 5)
    ];

    #endregion

    #region Private Properties

    private PlayerEventRepository Repository => new(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task Create_PersistsAllFieldsAndGeneratesId()
    {
        var input = new PlayerEventAddable { EventId = 1, PlayerId = 6 };

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 9);
        var expected = (created.Id, input.EventId, input.PlayerId);
        Assert.Equal(expected, ToValues(created));
        Context.ChangeTracker.Clear();
        var persisted = await Context.PlayerEvents.AsNoTracking().SingleAsync(item => item.Id == created.Id);
        Assert.Equal(expected, (persisted.Id, persisted.EventId, persisted.PlayerId));
        var all = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedPlayerEvents, all.Where(item => item.Id != created.Id).OrderBy(item => item.Id).Select(ToValues).ToArray());
    }

    [Theory]
    [InlineData(999, 1)]
    [InlineData(1, 999)]
    public async Task Create_UnknownEventOrPlayer_ThrowsAndLeavesDataUnchanged(int eventId, int playerId)
    {
        var input = new PlayerEventAddable { EventId = eventId, PlayerId = playerId };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.AddAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Create_DuplicatePair_ThrowsAndLeavesDataUnchanged()
    {
        var input = new PlayerEventAddable { EventId = 1, PlayerId = 1 };

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(input, CancellationToken.None));

        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Delete_CascadesOnlyItsScores()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);

        Context.ChangeTracker.Clear();
        var all = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedPlayerEvents.Skip(1), all.OrderBy(item => item.Id).Select(ToValues));
        Assert.Equal(216, await Context.Scores.CountAsync());
        Assert.False(await Context.Scores.AnyAsync(score => score.PlayerEventId == 1));
        Assert.Equal(7, await Context.Players.CountAsync());
        Assert.Equal(2, await Context.Events.CountAsync());
    }

    [Fact]
    public async Task Delete_UnknownId_ThrowsAndLeavesDataUnchanged()
    {
        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.DeleteAsync(999, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task GetAll_ReturnsAllPlayerEventsWithEveryField()
    {
        var all = await Repository.GetAllAsync(CancellationToken.None);

        Assert.Equal(ExpectedPlayerEvents, all.OrderBy(item => item.Id).Select(ToValues).ToArray());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public async Task GetById_ExistingId_ReturnsPlayerEvent(int id)
    {
        var result = await Repository.GetByIdAsync(id, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(ExpectedPlayerEvents.Single(item => item.Id == id), ToValues(result));
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsNull()
    {
        Assert.Null(await Repository.GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Update_PersistsAllFieldsAndPreservesScoresAndOtherPlayerEvents()
    {
        var input = new PlayerEventChangeable { Id = 1, EventId = 2, PlayerId = 6 };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        Context.ChangeTracker.Clear();
        var persisted = await Context.PlayerEvents.AsNoTracking().SingleAsync(item => item.Id == input.Id);
        Assert.Equal(ToValues(input), (persisted.Id, persisted.EventId, persisted.PlayerId));
        var all = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedPlayerEvents.Skip(1), all.Where(item => item.Id != input.Id).OrderBy(item => item.Id).Select(ToValues));
        Assert.Equal(246, await Context.Scores.CountAsync());
        Assert.Equal(30, await Context.Scores.CountAsync(score => score.PlayerEventId == input.Id));
    }

    [Fact]
    public async Task Update_UnchangedPair_DoesNotConflictWithItself()
    {
        var input = new PlayerEventChangeable { Id = 1, EventId = 1, PlayerId = 1 };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        await AssertOriginalDataAsync();
    }

    [Theory]
    [InlineData(999, 1, 1)]
    [InlineData(1, 999, 1)]
    [InlineData(1, 1, 999)]
    public async Task Update_UnknownIdEventOrPlayer_ThrowsAndLeavesDataUnchanged(int id, int eventId, int playerId)
    {
        var input = new PlayerEventChangeable { Id = id, EventId = eventId, PlayerId = playerId };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Update_DuplicatePair_ThrowsAndLeavesDataUnchanged()
    {
        var input = new PlayerEventChangeable { Id = 1, EventId = 1, PlayerId = 2 };

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        await AssertOriginalDataAsync();
    }

    #endregion

    #region Private Methods

    private static (int Id, int EventId, int PlayerId) ToValues(PlayerEventChangeable item)
        => (item.Id, item.EventId, item.PlayerId);

    private async Task AssertOriginalDataAsync()
    {
        Context.ChangeTracker.Clear();
        var all = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal(ExpectedPlayerEvents, all.OrderBy(item => item.Id).Select(ToValues).ToArray());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    #endregion
}
