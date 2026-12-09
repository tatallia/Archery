using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.Player;

namespace Archery.Domain.Logic;

public class PlayerService(IPlayerRepository repository) : IPlayerService
{
    #region Public Methods

    public Task<PlayerChangeable> CreatePlayerAsync(PlayerAddable player, CancellationToken cancellationToken)
        => repository.AddAsync(player, cancellationToken);

    public Task DeletePlayerAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<PlayerChangeable>> GetAllPlayersAsync(CancellationToken cancellationToken)
        => repository.GetAllAsync(cancellationToken);

    public Task<PlayerChangeable?> GetPlayerByIdAsync(int id, CancellationToken cancellationToken)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<PlayerChangeable> UpdatePlayerAsync(PlayerChangeable player, CancellationToken cancellationToken)
        => repository.UpdateAsync(player, cancellationToken);

    #endregion
}
