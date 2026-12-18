using Archery.Domain.Model.Player;

namespace Archery.Domain.Model.PlayerEvent;

public class EventPlayer : PlayerChangeable
{
    public int PlayerEventId { get; set; }
}
