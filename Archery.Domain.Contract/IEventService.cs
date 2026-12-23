using Archery.Domain.Model.Event;

namespace Archery.Domain.Contract;

public interface IEventService
{
    #region Public Methods

    Task<EventChangeable> CreateEventAsync(EventAddable eventToAdd, CancellationToken cancellationToken);

    Task DeleteEventAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<EventChangeable>> GetAllEventsAsync(int userId, CancellationToken cancellationToken);

    Task<EventFull?> GetEventByIdAsync(int id, CancellationToken cancellationToken);

    Task<EventChangeable> UpdateEventAsync(EventChangeable eventToUpdate, CancellationToken cancellationToken);

    #endregion
}