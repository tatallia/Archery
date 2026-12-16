using Archery.Domain.Model.Common;

namespace Archery.Domain.Model.ArcheryTrail;

public class ArcheryTrailChangeable : ArcheryTrailAddable, IAmIdentifiableById
{
    #region Public Properties

    public int Id { get; set; }

    #endregion
}