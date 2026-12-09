using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.PlayerEvent;

namespace Archery.Domain.Logic;

public class PlayerEventService(IPlayerEventRepository repository) : IPlayerEventService
{
    #region Public Methods

    public Task<PlayerEventChangeable> CreatePlayerEventAsync(PlayerEventAddable playerEvent, CancellationToken cancellationToken)
        => repository.AddAsync(playerEvent, cancellationToken);

    public Task DeletePlayerEventAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<PlayerEventChangeable>> GetAllPlayerEventsAsync(CancellationToken cancellationToken)
        => repository.GetAllAsync(cancellationToken);

    public Task<PlayerEventChangeable?> GetPlayerEventByIdAsync(int id, CancellationToken cancellationToken)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<PlayerEventChangeable> UpdatePlayerEventAsync(PlayerEventChangeable playerEvent, CancellationToken cancellationToken)
        => repository.UpdateAsync(playerEvent, cancellationToken);

    #endregion
}
