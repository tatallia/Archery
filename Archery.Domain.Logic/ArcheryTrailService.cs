using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.ArcheryTrail;

namespace Archery.Domain.Logic;

public class ArcheryTrailService(IArcheryTrailRepository repository) : IArcheryTrailService
{
    #region Public Methods

    public Task<ArcheryTrailChangeable> CreateArcheryTrailAsync(ArcheryTrailAddable trail, CancellationToken cancellationToken)
        => repository.AddAsync(trail, cancellationToken);

    public Task DeleteArcheryTrailAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<ArcheryTrailChangeable>> GetAllArcheryTrailsAsync(CancellationToken cancellationToken)
        => repository.GetAllAsync(cancellationToken);

    public Task<ArcheryTrailChangeable?> GetArcheryTrailByIdAsync(int id, CancellationToken cancellationToken)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<ArcheryTrailChangeable> UpdateArcheryTrailAsync(ArcheryTrailChangeable trail, CancellationToken cancellationToken)
        => repository.UpdateAsync(trail, cancellationToken);

    #endregion
}