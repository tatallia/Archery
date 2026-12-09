using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Player;

namespace Archery.Domain.Model.Event;

public class EventDetail
{
    #region Public Properties

    public required ArcheryTrailChangeable ArcheryTrail { get; set; }

    public DateTime Date { get; set; }

    public int Id { get; set; }

    public required string Name { get; set; }

    public IReadOnlyList<PlayerChangeable> Players { get; set; } = [];

    #endregion
}