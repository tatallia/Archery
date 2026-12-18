using Archery.Domain.Model.Common;

namespace Archery.Domain.Model.Player;

public class PlayerChangeable : PlayerAddable, IAmIdentifiableById
{
    #region Public Properties

    public int Id { get; set; }

    #endregion
}
