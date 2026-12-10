using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.Statistics;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository;

public class StatisticsRepository(ArcheryContext context) : IStatisticsRepository
{
    #region Public Methods

    public async Task<EventStatistics?> GetEventStatisticsAsync(int eventId, CancellationToken cancellationToken)
    {
        var eventEntity = await context.Events.AsNoTracking()
            .Include(item => item.ArcheryTrail)
            .Include(item => item.PlayerEvents!)
                .ThenInclude(item => item.Player)
            .Include(item => item.PlayerEvents!)
                .ThenInclude(item => item.Scores)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == eventId, cancellationToken);

        if (eventEntity is null)
        {
            return null;
        }

        var participants = (eventEntity.PlayerEvents ?? []).ToArray();
        var allScores = participants
            .SelectMany(item => item.Scores ?? [])
            .ToArray();

        var playerStatistics = participants
            .Select(ToEventPlayerStatistics)
            .OrderByDescending(item => item.TotalPoints)
            .ThenBy(item => item.PlayerId)
            .ToArray();

        var scoredPlayers = playerStatistics
            .Where(item => item.ScoredRounds > 0)
            .ToArray();

        var highestScore = scoredPlayers.Length > 0 ? scoredPlayers.Max(item => item.TotalPoints) : (int?)null;
        var totalRounds = checked(eventEntity.ArcheryTrail!.AnimalCount * participants.Length);
        var arrowCount = allScores.Sum(item => GetArrowCount(item.Points));
        var totalPoints = allScores.Sum(item => item.Points);

        return new EventStatistics
        {
            EventId = eventEntity.Id,
            EventName = eventEntity.Name,
            AnimalCount = eventEntity.ArcheryTrail.AnimalCount,
            TotalPoints = totalPoints,
            ArrowCount = arrowCount,
            ScoredRounds = allScores.Length,
            TotalRounds = totalRounds,
            AveragePointsPerArrow = Divide(totalPoints, arrowCount),
            FirstArrowHitPercentage = FirstArrowPercentage(allScores),
            ProgressPercentage = Percentage(allScores.Length, totalRounds),
            LeaderPlayerIds = scoredPlayers.Where(item => item.TotalPoints == highestScore).Select(item => item.PlayerId).ToArray(),
            Players = playerStatistics
        };
    }

    public async Task<PlayerStatistics?> GetPlayerStatisticsAsync(int playerId, CancellationToken cancellationToken)
    {
        var player = await context.Players.AsNoTracking()
            .Include(item => item.PlayerEvents!)
                .ThenInclude(item => item.Scores)
            .Include(item => item.PlayerEvents!)
                .ThenInclude(item => item.Event!)
                .ThenInclude(item => item.ArcheryTrail)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == playerId, cancellationToken);

        if (player is null)
        {
            return null;
        }

        var participations = (player.PlayerEvents ?? []).ToArray();
        var allScores = participations
            .SelectMany(item => item.Scores ?? [])
            .ToArray();

        var events = participations
            .Select(ToPlayerEventStatistics)
            .OrderBy(item => item.Date)
            .ThenBy(item => item.EventId)
            .ToArray();

        var totalPoints = allScores.Sum(item => item.Points);

        return new PlayerStatistics
        {
            PlayerId = player.Id,
            NickName = player.NickName,
            PlayedEvents = participations.Count(item => item.Scores is { Count: > 0 }),
            TotalPoints = totalPoints,
            ScoredRounds = allScores.Length,
            AveragePointsPerRound = Divide(totalPoints, allScores.Length),
            FirstArrowHitPercentage = FirstArrowPercentage(allScores),
            Events = events
        };
    }

    #endregion

    #region Private Methods

    private static decimal? Divide(int numerator, int denominator)
        => denominator == 0 ? null : (decimal)numerator / denominator;

    private static decimal? FirstArrowPercentage(Score[] scores)
        => Percentage(scores.Count(item => item.Points is 20 or 18 or 16), scores.Length);

    private static int GetArrowCount(int points) => points switch
    {
        20 or 18 or 16 => 1,
        14 or 12 or 10 => 2,
        8 or 6 or 4 or 0 => 3,
        _ => throw new InvalidOperationException($"Score points {points} cannot be used to calculate arrow statistics.")
    };

    private static decimal? Percentage(int numerator, int denominator)
        => denominator == 0 ? null : 100m * numerator / denominator;

    private static EventPlayerStatistics ToEventPlayerStatistics(PlayerEvent playerEvent)
    {
        var scores = (playerEvent.Scores ?? []).OrderBy(item => item.AnimalNumber).ToArray();
        var totalPoints = scores.Sum(item => item.Points);
        var cumulative = 0;
        var progress = scores.Select(score => new ScoreProgressPoint
        {
            AnimalNumber = score.AnimalNumber,
            Points = score.Points,
            CumulativePoints = cumulative += score.Points
        }).ToArray();

        return new EventPlayerStatistics
        {
            PlayerId = playerEvent.PlayerId,
            PlayerEventId = playerEvent.Id,
            NickName = playerEvent.Player!.NickName,
            TotalPoints = totalPoints,
            ScoredRounds = scores.Length,
            ArrowCount = scores.Sum(item => GetArrowCount(item.Points)),
            AveragePointsPerRound = Divide(totalPoints, scores.Length),
            FirstArrowHitPercentage = FirstArrowPercentage(scores),
            ScoreProgress = progress
        };
    }

    private static PlayerEventStatistics ToPlayerEventStatistics(PlayerEvent playerEvent)
    {
        var eventEntity = playerEvent.Event!;
        var trail = eventEntity.ArcheryTrail!;
        var scores = (playerEvent.Scores ?? []).ToArray();
        var totalPoints = scores.Sum(item => item.Points);
        return new PlayerEventStatistics
        {
            EventId = eventEntity.Id,
            PlayerEventId = playerEvent.Id,
            EventName = eventEntity.Name,
            Date = eventEntity.Date,
            ArcheryTrailId = trail.Id,
            ArcheryTrailName = trail.Name,
            ArcheryTrailLocation = trail.Location,
            TotalPoints = totalPoints,
            ScoredRounds = scores.Length,
            AveragePointsPerRound = Divide(totalPoints, scores.Length),
            FirstArrowHitPercentage = FirstArrowPercentage(scores)
        };
    }

    #endregion
}