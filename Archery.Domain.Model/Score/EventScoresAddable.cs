namespace Archery.Domain.Model.Score;

public class EventScoresAddable
{
    #region Public Properties

    public required IReadOnlyList<PlayerEventScoresAddable> PlayerEvents { get; set; }

    #endregion
}