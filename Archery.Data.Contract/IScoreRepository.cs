using Archery.Domain.Model.Score;

namespace Archery.Data.Contract;

public interface IScoreRepository
{
    #region Public Methods

    Task<ScoreChangeable> AddAsync(ScoreAddable score, CancellationToken cancellationToken);

    Task AddForEventAsync(int eventId, EventScoresAddable eventScores, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAndPlayerIdAsync(int eventId, int playerId, CancellationToken cancellationToken);

    Task<ScoreChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetByPlayerIdAsync(int playerId, CancellationToken cancellationToken);

    Task<ScoreChangeable> UpdateAsync(ScoreChangeable score, CancellationToken cancellationToken);

    #endregion
}
