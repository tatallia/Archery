using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.Event;

namespace Archery.Domain.Logic;

public class EventService(IEventRepository repository) : IEventService
{
    #region Public Methods

    public Task<EventChangeable> CreateEventAsync(EventAddable eventToAdd, CancellationToken cancellationToken)
        => repository.AddAsync(eventToAdd, cancellationToken);

    public Task DeleteEventAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<EventChangeable>> GetAllEventsAsync(CancellationToken cancellationToken)
        => repository.GetAllAsync(cancellationToken);

    public Task<EventChangeable?> GetEventByIdAsync(int id, CancellationToken cancellationToken)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<EventChangeable> UpdateEventAsync(EventChangeable eventToUpdate, CancellationToken cancellationToken)
        => repository.UpdateAsync(eventToUpdate, cancellationToken);

    #endregion
}
