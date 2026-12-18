using Archery.Domain.Model.Common;

namespace Archery.Domain.Model.Event;

public class EventChangeable : EventBase, IAmIdentifiableById
{
    #region Public Properties

    public int Id { get; set; }

    #endregion
}