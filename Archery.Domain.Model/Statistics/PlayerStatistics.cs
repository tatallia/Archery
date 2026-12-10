namespace Archery.Domain.Model.Statistics;

public sealed class PlayerStatistics
{
    public int PlayerId { get; set; }
    public required string NickName { get; set; }
    public int PlayedEvents { get; set; }
    public int TotalPoints { get; set; }
    public int ScoredRounds { get; set; }
    public decimal? AveragePointsPerRound { get; set; }
    public decimal? FirstArrowHitPercentage { get; set; }
    public IReadOnlyList<PlayerEventStatistics> Events { get; set; } = [];
}

public sealed class PlayerEventStatistics
{
    public int EventId { get; set; }
    public int PlayerEventId { get; set; }
    public required string EventName { get; set; }
    public DateTime Date { get; set; }
    public int ArcheryTrailId { get; set; }
    public required string ArcheryTrailName { get; set; }
    public required string ArcheryTrailLocation { get; set; }
    public int TotalPoints { get; set; }
    public int ScoredRounds { get; set; }
    public decimal? AveragePointsPerRound { get; set; }
    public decimal? FirstArrowHitPercentage { get; set; }
}
