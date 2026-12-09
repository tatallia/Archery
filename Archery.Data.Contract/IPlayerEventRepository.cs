using Archery.Domain.Model.PlayerEvent;

namespace Archery.Data.Contract;

public interface IPlayerEventRepository
{
    #region Public Methods

    Task<PlayerEventChangeable> AddAsync(PlayerEventAddable playerEvent, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PlayerEventChangeable>> GetAllAsync(CancellationToken cancellationToken);

    Task<PlayerEventChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<PlayerEventChangeable> UpdateAsync(PlayerEventChangeable playerEvent, CancellationToken cancellationToken);

    #endregion
}
