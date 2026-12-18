using Archery.Data.EF.Entities;
using Archery.Domain.Model.Statistics;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class StatisticsRepositoryTests : RepositoryTestsBase
{
    private StatisticsRepository Repository => new(Context);

    [Fact]
    public async Task GetEventStatistics_CalculatesScoresProgressLeadersAndArrowStatistics()
    {
        await SetKnownScoresAsync();

        var result = await Repository.GetEventStatisticsAsync(1, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((1, "Novemberturnier Linz", 30), (result.EventId, result.EventName, result.AnimalCount));
        Assert.Equal((54, 10, 5, 150), (result.TotalPoints, result.ArrowCount, result.ScoredRounds, result.TotalRounds));
        Assert.Equal(5.4m, result.AveragePointsPerArrow);
        Assert.Equal(40m, result.FirstArrowHitPercentage);
        Assert.Equal(100m * 5 / 150, result.ProgressPercentage);
        Assert.Equal(new[] { 1 }, result.LeaderPlayerIds);
        Assert.Equal(5, result.Players.Count);
        var first = result.Players.Single(item => item.PlayerId == 1);
        Assert.Equal((1, "RobinH", 30, 3, 6), (first.PlayerEventId, first.NickName, first.TotalPoints, first.ScoredRounds, first.ArrowCount));
        Assert.Equal(10m, first.AveragePointsPerRound);
        Assert.Equal(100m / 3, first.FirstArrowHitPercentage);
        Assert.Equal(new[] { (1, 20, 20), (2, 10, 30), (4, 0, 30) },
            first.ScoreProgress.Select(item => (item.AnimalNumber, item.Points, item.CumulativePoints)));
        var noScores = result.Players.Single(item => item.PlayerId == 3);
        Assert.Equal(0, noScores.ScoredRounds);
        Assert.Null(noScores.AveragePointsPerRound);
        Assert.Null(noScores.FirstArrowHitPercentage);
        Assert.Empty(noScores.ScoreProgress);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        Assert.Equal(1, json.RootElement.GetProperty("eventId").GetInt32());
        Assert.Equal(5, json.RootElement.GetProperty("players").GetArrayLength());
    }

    [Fact]
    public async Task GetPlayerStatistics_UsesWeightedAveragesAndChronologicalEventHistory()
    {
        await SetKnownScoresAsync();

        var result = await Repository.GetPlayerStatisticsAsync(1, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal((1, "RobinH", 2, 62, 5), (result.PlayerId, result.NickName, result.PlayedEvents, result.TotalPoints, result.ScoredRounds));
        Assert.Equal(12.4m, result.AveragePointsPerRound);
        Assert.Equal(40m, result.FirstArrowHitPercentage);
        Assert.Equal(new[] { 1, 2 }, result.Events.Select(item => item.EventId));
        Assert.Equal(new[] { 30, 32 }, result.Events.Select(item => item.TotalPoints));
        Assert.Equal(new[] { 1, 6 }, result.Events.Select(item => item.PlayerEventId));
        Assert.Equal("Muehlviertler Bogenwald", result.Events[1].ArcheryTrailName);
        Assert.Equal("Freistadt", result.Events[1].ArcheryTrailLocation);
        Assert.Equal(50m, result.Events[1].FirstArrowHitPercentage);
    }

    [Fact]
    public async Task GetEventStatistics_TiedLeadersAndNoScores_AreRepresentedWithoutInventingValues()
    {
        await SetKnownScoresAsync();
        var secondPlayerScores = await Context.Scores.Where(item => item.PlayerEventId == 2).ToListAsync();
        secondPlayerScores.Single(item => item.AnimalNumber == 3).RatingId = await RatingIdAsync(14);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var tied = await Repository.GetEventStatisticsAsync(1, CancellationToken.None);

        Assert.NotNull(tied);
        Assert.Equal(new[] { 1, 2 }, tied.LeaderPlayerIds.Order());
        var eventScores = await Context.Scores.Where(item => item.PlayerEvent!.EventId == 1).ToListAsync();
        Context.Scores.RemoveRange(eventScores);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
        var empty = await Repository.GetEventStatisticsAsync(1, CancellationToken.None);
        Assert.NotNull(empty);
        Assert.Empty(empty.LeaderPlayerIds);
        Assert.Null(empty.AveragePointsPerArrow);
        Assert.Null(empty.FirstArrowHitPercentage);
        Assert.Equal(0m, empty.ProgressPercentage);
        Assert.Equal(5, empty.Players.Count);
    }

    [Fact]
    public async Task GetStatistics_UnknownAndUnplayedEntities_AreDistinguished()
    {
        Assert.Null(await Repository.GetEventStatisticsAsync(999, CancellationToken.None));
        Assert.Null(await Repository.GetPlayerStatisticsAsync(999, CancellationToken.None));
        var player = await Repository.GetPlayerStatisticsAsync(6, CancellationToken.None);
        Assert.NotNull(player);
        Assert.Equal(0, player.PlayedEvents);
        Assert.Equal(0, player.TotalPoints);
        Assert.Null(player.AveragePointsPerRound);
        Assert.Null(player.FirstArrowHitPercentage);
        Assert.Empty(player.Events);
        var eventEntity = new Event { Name = "No participants", ArcheryTrailId = 1, Date = new DateTime(2027, 1, 1) };
        await Context.Events.AddAsync(eventEntity);
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
        var emptyEvent = await Repository.GetEventStatisticsAsync(eventEntity.Id, CancellationToken.None);
        Assert.NotNull(emptyEvent);
        Assert.Empty(emptyEvent.Players);
        Assert.Null(emptyEvent.ProgressPercentage);
        Assert.Null(emptyEvent.AveragePointsPerArrow);
        Assert.Null(emptyEvent.FirstArrowHitPercentage);
    }

    [Theory]
    [InlineData(20, 1, 100)]
    [InlineData(18, 1, 100)]
    [InlineData(16, 1, 100)]
    [InlineData(14, 2, 0)]
    [InlineData(12, 2, 0)]
    [InlineData(10, 2, 0)]
    [InlineData(8, 3, 0)]
    [InlineData(6, 3, 0)]
    [InlineData(4, 3, 0)]
    [InlineData(0, 3, 0)]
    public async Task GetEventStatistics_MapsEveryPointsValueToArrowCount(int points, int arrows, int firstArrowPercentage)
    {
        var scores = await Context.Scores.Where(item => item.PlayerEvent!.EventId == 1).ToListAsync();
        Context.Scores.RemoveRange(scores);
        await Context.SaveChangesAsync();
        Context.Scores.Add(new Score { PlayerEventId = 1, AnimalNumber = 1, RatingId = await RatingIdAsync(points) });
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();

        var result = await Repository.GetEventStatisticsAsync(1, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(arrows, result.ArrowCount);
        Assert.Equal(firstArrowPercentage, result.FirstArrowHitPercentage);
        Assert.Equal((decimal)points / arrows, result.AveragePointsPerArrow);
    }

    [Fact]
    public async Task GetPlayerStatistics_RegisteredWithoutScores_IncludesHistoryButNotPlayedEvent()
    {
        await SetKnownScoresAsync();
        var player = await Repository.GetPlayerStatisticsAsync(3, CancellationToken.None);
        Assert.NotNull(player);
        Assert.Equal(1, player.PlayedEvents);
        var unplayed = player.Events.Single(item => item.EventId == 1);
        Assert.Equal(0, unplayed.ScoredRounds);
        Assert.Null(unplayed.FirstArrowHitPercentage);
        Assert.Null(unplayed.AveragePointsPerRound);
    }

    private async Task SetKnownScoresAsync()
    {
        var existing = await Context.Scores.Where(item => item.PlayerEvent!.EventId == 1 || item.PlayerEventId == 6).ToListAsync();
        Context.Scores.RemoveRange(existing);
        await Context.SaveChangesAsync();
        Context.Scores.AddRange(
            new Score { PlayerEventId = 1, AnimalNumber = 1, RatingId = await RatingIdAsync(20) },
            new Score { PlayerEventId = 1, AnimalNumber = 2, RatingId = await RatingIdAsync(10) },
            new Score { PlayerEventId = 1, AnimalNumber = 4, RatingId = await RatingIdAsync(0) },
            new Score { PlayerEventId = 2, AnimalNumber = 1, RatingId = await RatingIdAsync(16) },
            new Score { PlayerEventId = 2, AnimalNumber = 3, RatingId = await RatingIdAsync(8) },
            new Score { PlayerEventId = 6, AnimalNumber = 1, RatingId = await RatingIdAsync(14) },
            new Score { PlayerEventId = 6, AnimalNumber = 2, RatingId = await RatingIdAsync(18) });
        await Context.SaveChangesAsync();
        Context.ChangeTracker.Clear();
    }

    private Task<int> RatingIdAsync(int points)
        => Context.Ratings.Where(rating => rating.Points == points).Select(rating => rating.Id).SingleAsync();
}
