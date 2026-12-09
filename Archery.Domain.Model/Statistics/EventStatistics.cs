namespace Archery.Domain.Model.Statistics;

public sealed class EventStatistics
{
    public int EventId { get; set; }
    public required string EventName { get; set; }
    public int AnimalCount { get; set; }
    public int TotalPoints { get; set; }
    public int ArrowCount { get; set; }
    public int ScoredRounds { get; set; }
    public int TotalRounds { get; set; }
    public decimal? AveragePointsPerArrow { get; set; }
    public decimal? FirstArrowHitPercentage { get; set; }
    public decimal? ProgressPercentage { get; set; }
    public IReadOnlyList<int> LeaderPlayerIds { get; set; } = [];
    public IReadOnlyList<EventPlayerStatistics> Players { get; set; } = [];
}

public sealed class EventPlayerStatistics
{
    public int PlayerId { get; set; }
    public int PlayerEventId { get; set; }
    public required string NickName { get; set; }
    public int TotalPoints { get; set; }
    public int ScoredRounds { get; set; }
    public int ArrowCount { get; set; }
    public decimal? AveragePointsPerRound { get; set; }
    public decimal? FirstArrowHitPercentage { get; set; }
    public IReadOnlyList<ScoreProgressPoint> ScoreProgress { get; set; } = [];
}

public sealed class ScoreProgressPoint
{
    public int AnimalNumber { get; set; }
    public int Points { get; set; }
    public int CumulativePoints { get; set; }
}
