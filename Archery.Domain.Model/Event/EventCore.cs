using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.PlayerEvent;

namespace Archery.Domain.Model.Event;

public class EventCore : EventChangeable
{
    #region Public Properties

    public required ArcheryTrailChangeable ArcheryTrail { get; set; }

    public ICollection<PlayerEventChangeable>? PlayerEvents { get; set; }

    #endregion
}