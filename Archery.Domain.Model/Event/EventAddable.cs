using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Player;

namespace Archery.Domain.Model.Event;

public class EventAddable
{
    #region Public Properties

    public ArcheryTrailAddable? ArcheryTrail { get; set; }

    public DateTime Date { get; set; }

    public required string Name { get; set; }

    public IEnumerable<PlayerAddable> Players { get; set; } = [];

    #endregion
}