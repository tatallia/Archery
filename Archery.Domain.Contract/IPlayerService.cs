using Archery.Domain.Model.Player;

namespace Archery.Domain.Contract;

public interface IPlayerService
{
    #region Public Methods

    Task<PlayerChangeable> CreatePlayerAsync(PlayerAddable player, CancellationToken cancellationToken);

    Task DeletePlayerAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerChangeable>> GetAllPlayersAsync(CancellationToken cancellationToken);

    Task<PlayerChangeable?> GetPlayerByIdAsync(int id, CancellationToken cancellationToken);

    Task<PlayerChangeable> UpdatePlayerAsync(PlayerChangeable player, CancellationToken cancellationToken);

    #endregion
}
