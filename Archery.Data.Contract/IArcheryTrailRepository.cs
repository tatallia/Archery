using Archery.Domain.Model.ArcheryTrail;

namespace Archery.Data.Contract;

public interface IArcheryTrailRepository
{
    #region Public Methods

    Task<ArcheryTrailChangeable> Create(ArcheryTrailAddable trail, CancellationToken cancellationToken);

    Task Delete(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArcheryTrailChangeable>> LoadAll(CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable?> LoadByPrimaryKey(int id, CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable> Update(ArcheryTrailChangeable trail, CancellationToken cancellationToken);

    #endregion
}