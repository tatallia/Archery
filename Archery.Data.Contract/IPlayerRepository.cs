using Archery.Domain.Model.Player;

namespace Archery.Data.Contract;

public interface IPlayerRepository
{
    #region Public Methods

    Task<PlayerChangeable> AddAsync(PlayerAddable player, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerChangeable>> GetAllAsync(CancellationToken cancellationToken);

    Task<PlayerChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<PlayerChangeable> UpdateAsync(PlayerChangeable player, CancellationToken cancellationToken);

    #endregion
}
