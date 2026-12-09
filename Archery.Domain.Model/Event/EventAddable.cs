namespace Archery.Domain.Model.Event;

public class EventAddable
{
    #region Public Properties

    public int ArcheryTrailId { get; set; }

    public DateTime Date { get; set; }

    public required string Name { get; set; }

    public IReadOnlyCollection<int> PlayerIds { get; set; } = [];

    #endregion
}