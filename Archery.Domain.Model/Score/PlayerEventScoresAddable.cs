namespace Archery.Domain.Model.Score;

public class PlayerEventScoresAddable
{
    #region Public Properties

    public int PlayerEventId { get; set; }

    public required IReadOnlyList<AnimalScoreAddable> Scores { get; set; }

    #endregion
}