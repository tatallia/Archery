using Archery.Domain.Model.Event;

namespace Archery.Data.Contract;

public interface IEventRepository
{
    #region Public Methods

    Task<EventChangeable> AddAsync(EventAddable eventToAdd, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventChangeable>> GetAllAsync(int userId, CancellationToken cancellationToken);

    Task<EventFull?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<EventChangeable> UpdateAsync(EventChangeable eventToUpdate, CancellationToken cancellationToken);

    #endregion
}