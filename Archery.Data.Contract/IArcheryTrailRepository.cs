using Archery.Domain.Model.ArcheryTrail;

namespace Archery.Data.Contract;

public interface IArcheryTrailRepository
{
    #region Public Methods

    Task<ArcheryTrailChangeable> AddAsync(ArcheryTrailAddable trail, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArcheryTrailChangeable>> GetAllAsync(CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable> UpdateAsync(ArcheryTrailChangeable trail, CancellationToken cancellationToken);

    #endregion
}