using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Player;

namespace Archery.Domain.Model.Event;

public class EventAddable : EventBase
{
    #region Public Properties

    public ArcheryTrailAddable? ArcheryTrail { get; set; }

    public IEnumerable<PlayerAddable> Players { get; set; } = [];

    #endregion
}