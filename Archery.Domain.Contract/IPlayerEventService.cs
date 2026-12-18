using Archery.Domain.Model.PlayerEvent;

namespace Archery.Domain.Contract;

public interface IPlayerEventService
{
    #region Public Methods

    Task<PlayerEventChangeable> CreatePlayerEventAsync(PlayerEventAddable playerEvent, CancellationToken cancellationToken);

    Task DeletePlayerEventAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerEventChangeable>> GetAllPlayerEventsAsync(CancellationToken cancellationToken);

    Task<PlayerEventChangeable?> GetPlayerEventByIdAsync(int id, CancellationToken cancellationToken);

    Task<PlayerEventChangeable> UpdatePlayerEventAsync(PlayerEventChangeable playerEvent, CancellationToken cancellationToken);

    #endregion
}
