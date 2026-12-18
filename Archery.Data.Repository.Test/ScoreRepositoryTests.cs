using Archery.Domain.Model.Score;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class ScoreRepositoryTests : RepositoryTestsBase
{
    #region Private Properties

    private ScoreRepository Repository => new(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task Create_PersistsAllFieldsAndGeneratesId()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);
        var input = new ScoreAddable { PlayerEventId = 1, AnimalNumber = 1, Points = 20 };

        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 246);
        var expected = (created.Id, input.PlayerEventId, input.AnimalNumber, input.Points);
        Assert.Equal(expected, ToValues(created));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Scores.AsNoTracking().Include(item => item.Rating).SingleAsync(item => item.Id == created.Id);
        Assert.Equal(expected, (persisted.Id, persisted.PlayerEventId, persisted.AnimalNumber, persisted.Rating!.Points));
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Fact]
    public async Task Create_UnknownPlayerEvent_ThrowsAndLeavesDataUnchanged()
    {
        var input = new ScoreAddable { PlayerEventId = 999, AnimalNumber = 1, Points = 20 };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.AddAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Create_DuplicatePair_ThrowsAndLeavesDataUnchanged()
    {
        var input = new ScoreAddable { PlayerEventId = 1, AnimalNumber = 1, Points = 20 };

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(input, CancellationToken.None));

        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Delete_RemovesOnlyTheScore()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);

        Context.ChangeTracker.Clear();
        Assert.Null(await Repository.GetByIdAsync(1, CancellationToken.None));
        Assert.Equal(245, await Context.Scores.CountAsync());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal((2, 1, 2, 10), ToValues((await Repository.GetByIdAsync(2, CancellationToken.None))!));
    }

    [Fact]
    public async Task Delete_UnknownId_ThrowsAndLeavesDataUnchanged()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.DeleteAsync(999, CancellationToken.None));

        await AssertOriginalDataAsync();
    }

    [Theory]
    [InlineData(1, 150, new int[] { 1, 2, 3, 4, 5 })]
    [InlineData(2, 96, new int[] { 6, 7, 8, 9 })]
    [InlineData(999, 0, new int[] { })]
    public async Task GetByEventId_ReturnsOnlyEventScoresWithAllFields(int eventId, int count, int[] playerEventIds)
    {
        var expected = await Context.Scores.AsNoTracking()
            .Where(item => playerEventIds.Contains(item.PlayerEventId))
            .OrderBy(item => item.Id)
            .Select(item => new { item.Id, item.PlayerEventId, item.AnimalNumber, Points = item.Rating!.Points }).ToListAsync();

        var actual = await Repository.GetByEventIdAsync(eventId, CancellationToken.None);

        Assert.Equal(count, actual.Count);
        Assert.Equal(expected.Select(item => (item.Id, item.PlayerEventId, item.AnimalNumber, item.Points)),
            actual.OrderBy(item => item.Id).Select(ToValues));
    }

    [Theory]
    [InlineData(1, 1, 1, 30)]
    [InlineData(2, 1, 6, 24)]
    [InlineData(1, 2, 2, 30)]
    [InlineData(1, 5, 0, 0)]
    [InlineData(1, 6, 0, 0)]
    [InlineData(999, 1, 0, 0)]
    [InlineData(1, 999, 0, 0)]
    public async Task GetByEventIdAndPlayerId_ReturnsOnlyMatchingScores(int eventId, int playerId, int playerEventId, int count)
    {
        var expected = await Context.Scores.AsNoTracking()
            .Where(item => item.PlayerEventId == playerEventId)
            .OrderBy(item => item.Id)
            .Select(item => new { item.Id, item.PlayerEventId, item.AnimalNumber, Points = item.Rating!.Points }).ToListAsync();

        var actual = await Repository.GetByEventIdAndPlayerIdAsync(eventId, playerId, CancellationToken.None);

        Assert.Equal(count, actual.Count);
        Assert.Equal(expected.Select(item => (item.Id, item.PlayerEventId, item.AnimalNumber, item.Points)),
            actual.OrderBy(item => item.Id).Select(ToValues));
    }

    [Theory]
    [InlineData(1, 54, new int[] { 1, 6 })]
    [InlineData(5, 24, new int[] { 9 })]
    [InlineData(6, 0, new int[] { })]
    [InlineData(999, 0, new int[] { })]
    public async Task GetByPlayerId_ReturnsOnlyPlayerScoresWithAllFields(int playerId, int count, int[] playerEventIds)
    {
        var expected = await Context.Scores.AsNoTracking()
            .Where(item => playerEventIds.Contains(item.PlayerEventId))
            .OrderBy(item => item.Id)
            .Select(item => new { item.Id, item.PlayerEventId, item.AnimalNumber, Points = item.Rating!.Points }).ToListAsync();

        var actual = await Repository.GetByPlayerIdAsync(playerId, CancellationToken.None);

        Assert.Equal(count, actual.Count);
        Assert.Equal(expected.Select(item => (item.Id, item.PlayerEventId, item.AnimalNumber, item.Points)),
            actual.OrderBy(item => item.Id).Select(ToValues));
    }

    [Fact]
    public async Task GetById_ReturnsScoreOrNull()
    {
        var result = await Repository.GetByIdAsync(1, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((1, 1, 1, 16), ToValues(result));
        Assert.Null(await Repository.GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task Update_PersistsAllFieldsAndPreservesOtherScores()
    {
        await Repository.DeleteAsync(31, CancellationToken.None);
        var input = new ScoreChangeable { Id = 1, PlayerEventId = 2, AnimalNumber = 1, Points = 0 };

        var updated = await Repository.UpdateAsync(input, CancellationToken.None);

        Assert.Equal(ToValues(input), ToValues(updated));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Scores.AsNoTracking().Include(item => item.Rating).SingleAsync(item => item.Id == 1);
        Assert.Equal(ToValues(input), (persisted.Id, persisted.PlayerEventId, persisted.AnimalNumber, persisted.Rating!.Points));
        Assert.Equal(16, await Context.Ratings.Where(item => item.Id == 3).Select(item => item.Points).SingleAsync());
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.Equal(245, await Context.Scores.CountAsync());
        Assert.Equal((2, 1, 2, 10), ToValues((await Repository.GetByIdAsync(2, CancellationToken.None))!));
    }

    [Fact]
    public async Task Update_UnchangedPair_DoesNotConflictWithItself()
    {
        var input = new ScoreChangeable { Id = 1, PlayerEventId = 1, AnimalNumber = 1, Points = 16 };

        Assert.Equal(ToValues(input), ToValues(await Repository.UpdateAsync(input, CancellationToken.None)));
        await AssertOriginalDataAsync();
    }

    [Theory]
    [InlineData(999, 1)]
    [InlineData(1, 999)]
    public async Task Update_UnknownIdOrPlayerEvent_ThrowsAndLeavesDataUnchanged(int id, int playerEventId)
    {
        var input = new ScoreChangeable { Id = id, PlayerEventId = playerEventId, AnimalNumber = 1, Points = 20 };

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        Assert.Contains("999", exception.Message);
        await AssertOriginalDataAsync();
    }

    [Fact]
    public async Task Update_DuplicatePair_ThrowsAndLeavesDataUnchanged()
    {
        var input = new ScoreChangeable { Id = 1, PlayerEventId = 1, AnimalNumber = 2, Points = 20 };

        await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.UpdateAsync(input, CancellationToken.None));

        await AssertOriginalDataAsync();
    }

    #endregion

    #region Private Methods

    private static (int Id, int PlayerEventId, int AnimalNumber, int Points) ToValues(ScoreChangeable item)
        => (item.Id, item.PlayerEventId, item.AnimalNumber, item.Points);

    private async Task AssertOriginalDataAsync()
    {
        Context.ChangeTracker.Clear();
        Assert.Equal(246, await Context.Scores.CountAsync());
        Assert.Equal((1, 1, 1, 16), ToValues((await Repository.GetByIdAsync(1, CancellationToken.None))!));
    }

    #endregion
}

[Trait("Category", "Integration")]
public sealed class ScoreValidationTests : RepositoryTestsBase
{
    private ScoreRepository Repository => new(Context);

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    [InlineData(14)]
    [InlineData(16)]
    [InlineData(18)]
    [InlineData(20)]
    public async Task Create_ValidPoints_PersistsScore(int points)
    {
        await Repository.DeleteAsync(1, CancellationToken.None);
        var score = new ScoreAddable { PlayerEventId = 1, AnimalNumber = 1, Points = points };

        var created = await Repository.AddAsync(score, CancellationToken.None);

        Assert.Equal(points, created.Points);
        Context.ChangeTracker.Clear();
        var persisted = await Context.Scores.AsNoTracking().Include(item => item.Rating).SingleAsync(item => item.Id == created.Id);
        Assert.Equal((1, 1, points), (persisted.PlayerEventId, persisted.AnimalNumber, persisted.Rating!.Points));
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(19)]
    [InlineData(22)]
    public async Task Create_InvalidPoints_ThrowsAndLeavesScoresUnchanged(int points)
    {
        await Repository.DeleteAsync(1, CancellationToken.None);
        var score = new ScoreAddable { PlayerEventId = 1, AnimalNumber = 1, Points = points };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddAsync(score, CancellationToken.None));

        Assert.Contains("Points must be", exception.Message);
        Context.ChangeTracker.Clear();
        Assert.Equal(245, await Context.Scores.CountAsync());
        Assert.False(await Context.Scores.AnyAsync(item => item.PlayerEventId == 1 && item.AnimalNumber == 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(12)]
    [InlineData(14)]
    [InlineData(16)]
    [InlineData(18)]
    [InlineData(20)]
    public async Task Update_ValidPoints_PersistsScore(int points)
    {
        var score = new ScoreChangeable { Id = 1, PlayerEventId = 1, AnimalNumber = 1, Points = points };

        var updated = await Repository.UpdateAsync(score, CancellationToken.None);

        Assert.Equal(points, updated.Points);
        Context.ChangeTracker.Clear();
        var persisted = await Context.Scores.AsNoTracking().Include(item => item.Rating).SingleAsync(item => item.Id == 1);
        Assert.Equal((1, 1, points), (persisted.PlayerEventId, persisted.AnimalNumber, persisted.Rating!.Points));
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(19)]
    [InlineData(22)]
    public async Task Update_InvalidPoints_ThrowsAndLeavesScoreUnchanged(int points)
    {
        var score = new ScoreChangeable { Id = 1, PlayerEventId = 1, AnimalNumber = 1, Points = points };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.UpdateAsync(score, CancellationToken.None));

        Assert.Contains("Points must be", exception.Message);
        Context.ChangeTracker.Clear();
        var persisted = await Context.Scores.AsNoTracking().Include(item => item.Rating).SingleAsync(item => item.Id == 1);
        Assert.Equal((1, 1, 16), (persisted.PlayerEventId, persisted.AnimalNumber, persisted.Rating!.Points));
        Assert.Equal(246, await Context.Scores.CountAsync());
    }
}
