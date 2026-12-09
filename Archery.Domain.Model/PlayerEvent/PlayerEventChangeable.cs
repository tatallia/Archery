using Archery.Domain.Model.Common;

namespace Archery.Domain.Model.PlayerEvent;

public class PlayerEventChangeable : PlayerEventAddable, IAmIdentifiableById
{
    #region Public Properties

    public int Id { get; set; }

    #endregion
}
