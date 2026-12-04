using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.ArcheryTrail;

namespace Archery.Domain.Logic;

public class ArcheryTrailService(IArcheryTrailRepository repository) : IArcheryTrailService
{
    #region Public Methods

    public Task<ArcheryTrailChangeable> Create(ArcheryTrailAddable trail, CancellationToken cancellationToken)
        => repository.Create(trail, cancellationToken);

    public Task Delete(int id, CancellationToken cancellationToken)
        => repository.Delete(id, cancellationToken);

    public Task<IReadOnlyList<ArcheryTrailChangeable>> LoadAll(CancellationToken cancellationToken)
        => repository.LoadAll(cancellationToken);

    public Task<ArcheryTrailChangeable?> LoadByPrimaryKey(int id, CancellationToken cancellationToken)
        => repository.LoadByPrimaryKey(id, cancellationToken);

    public Task<ArcheryTrailChangeable> Update(ArcheryTrailChangeable trail, CancellationToken cancellationToken)
        => repository.Update(trail, cancellationToken);

    #endregion
}