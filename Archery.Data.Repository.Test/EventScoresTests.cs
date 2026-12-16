using Archery.Domain.Model.Score;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class EventScoresTests : RepositoryTestsBase
{
    private ScoreRepository Repository => new(Context);

    [Fact]
    public async Task CreateScoresForEvent_ValidBatch_PersistsAllScores()
    {
        var removed = await Context.Scores.Where(score => score.Id == 1 || score.Id == 30 || score.Id == 31).ToListAsync();
        Context.Scores.RemoveRange(removed);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
        var input = Batch((1, 1, 20), (1, 30, 0), (2, 1, 18));

        await Repository.AddForEventAsync(1, input, CancellationToken.None);

        Context.ChangeTracker.Clear();
        var scores = await Context.Scores.AsNoTracking().Include(score => score.Rating)
            .Where(score => (score.PlayerEventId == 1 && (score.AnimalNumber == 1 || score.AnimalNumber == 30))
                || (score.PlayerEventId == 2 && score.AnimalNumber == 1))
            .OrderBy(score => score.PlayerEventId).ThenBy(score => score.AnimalNumber).ToListAsync();
        Assert.Equal(new[] { (1, 1, 20), (1, 30, 0), (2, 1, 18) },
            scores.Select(score => (score.PlayerEventId, score.AnimalNumber, score.Rating!.Points)));
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.All(scores, score => Assert.True(score.Id > 246));
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Fact]
    public async Task CreateScoresForEvent_DatabaseError_RollsBackTheBatch()
    {
        var removed = await Context.Scores.Where(score => score.Id == 1 || score.Id == 31).ToListAsync();
        Context.Scores.RemoveRange(removed);
        await Context.SaveChangesAsync();
        await Context.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER reject_test_score BEFORE INSERT ON score FOR EACH ROW BEGIN IF (SELECT points FROM rating WHERE id = NEW.rating_id) = 18 THEN SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Test insert failure'; END IF; END");
        var before = await ScoreValuesAsync();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            Repository.AddForEventAsync(1, Batch((1, 1, 20), (2, 1, 18)), CancellationToken.None));

        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Theory]
    [InlineData(0, 20, "positive animal number")]
    [InlineData(31, 20, "animal count of 30")]
    [InlineData(1, 2, "Points must be")]
    public async Task CreateScoresForEvent_InvalidScore_ThrowsAndDoesNotSave(int animalNumber, int points, string message)
    {
        var before = await ScoreValuesAsync();
        var input = Batch((1, 1, 20), (2, animalNumber, points));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => Repository.AddForEventAsync(1, input, CancellationToken.None));

        Assert.Contains(message, exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Fact]
    public async Task CreateScoresForEvent_EmptyBatch_ThrowsAndDoesNotSave()
    {
        var before = await ScoreValuesAsync();
        var input = new EventScoresAddable { PlayerEvents = [] };

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => Repository.AddForEventAsync(1, input, CancellationToken.None));

        Assert.Contains("At least one", exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Theory]
    [InlineData(6)]
    [InlineData(999)]
    public async Task CreateScoresForEvent_WrongOrUnknownPlayerEvent_ThrowsAndDoesNotSave(int playerEventId)
    {
        var before = await ScoreValuesAsync();
        var input = Batch((1, 1, 20), (playerEventId, 1, 18));

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => Repository.AddForEventAsync(1, input, CancellationToken.None));

        Assert.Contains("belong to the specified event", exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Fact]
    public async Task CreateScoresForEvent_UnknownEvent_ThrowsAndDoesNotSave()
    {
        var before = await ScoreValuesAsync();

        var exception = await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            Repository.AddForEventAsync(999, Batch((1, 1, 20)), CancellationToken.None));

        Assert.Contains("999", exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Fact]
    public async Task CreateScoresForEvent_DuplicateInRequest_ThrowsAndDoesNotSave()
    {
        var before = await ScoreValuesAsync();
        var input = new EventScoresAddable
        {
            PlayerEvents =
            [
                new PlayerEventScoresAddable { PlayerEventId = 1, Scores = [new AnimalScoreAddable { AnimalNumber = 1, Points = 20 }] },
                new PlayerEventScoresAddable { PlayerEventId = 1, Scores = [new AnimalScoreAddable { AnimalNumber = 1, Points = 18 }] }
            ]
        };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddForEventAsync(1, input, CancellationToken.None));

        Assert.Contains("duplicate", exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    [Fact]
    public async Task CreateScoresForEvent_ExistingScore_ThrowsAndDoesNotSaveOtherScores()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);
        var before = await ScoreValuesAsync();
        var input = Batch((1, 1, 20), (2, 1, 18));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => Repository.AddForEventAsync(1, input, CancellationToken.None));

        Assert.Contains("already exists", exception.Message);
        Assert.Equal(before, await ScoreValuesAsync());
    }

    private async Task<(int Id, int PlayerEventId, int AnimalNumber, int Points)[]> ScoreValuesAsync()
    {
        Context.ChangeTracker.Clear();
        var scores = await Context.Scores.AsNoTracking().Include(score => score.Rating).OrderBy(score => score.Id).ToListAsync();
        return scores.Select(score => (score.Id, score.PlayerEventId, score.AnimalNumber, score.Rating!.Points)).ToArray();
    }

    private static EventScoresAddable Batch(params (int PlayerEventId, int AnimalNumber, int Points)[] scores)
        => new()
        {
            PlayerEvents = scores.GroupBy(score => score.PlayerEventId)
                .Select(group => new PlayerEventScoresAddable
                {
                    PlayerEventId = group.Key,
                    Scores = group.Select(score => new AnimalScoreAddable
                    {
                        AnimalNumber = score.AnimalNumber,
                        Points = score.Points
                    }).ToArray()
                }).ToArray()
        };
}
