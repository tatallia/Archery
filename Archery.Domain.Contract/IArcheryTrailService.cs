using Archery.Domain.Model.ArcheryTrail;

namespace Archery.Domain.Contract;

public interface IArcheryTrailService
{
    #region Public Methods

    Task<ArcheryTrailChangeable> CreateArcheryTrailAsync(ArcheryTrailAddable trail, CancellationToken cancellationToken);

    Task DeleteArcheryTrailAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ArcheryTrailChangeable>> GetAllArcheryTrailsAsync(CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable?> GetArcheryTrailByIdAsync(int id, CancellationToken cancellationToken);

    Task<ArcheryTrailChangeable> UpdateArcheryTrailAsync(ArcheryTrailChangeable trail, CancellationToken cancellationToken);

    #endregion
}