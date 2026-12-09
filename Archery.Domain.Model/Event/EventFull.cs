using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.PlayerEvent;

namespace Archery.Domain.Model.Event;

public class EventFull : EventChangeable
{
    #region Public Properties

    public required ArcheryTrailChangeable ArcheryTrail { get; set; }

    public IReadOnlyList<EventPlayer> Players { get; set; } = [];

    #endregion
}