using Archery.Domain.Model.Common;

namespace Archery.Domain.Model.Score;

public class ScoreChangeable : ScoreAddable, IAmIdentifiableById
{
    #region Public Properties

    public int Id { get; set; }

    #endregion
}
