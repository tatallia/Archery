using Archery.Domain.Model.Score;

namespace Archery.Domain.Contract;

public interface IScoreService
{
    #region Public Methods

    Task<ScoreChangeable> CreateScoreAsync(ScoreAddable score, CancellationToken cancellationToken);

    Task CreateScoresForEventAsync(int eventId, EventScoresAddable eventScores, CancellationToken cancellationToken);

    Task DeleteScoreAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetScoresByEventIdAsync(int eventId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetScoresByEventIdAndPlayerIdAsync(int eventId, int playerId, CancellationToken cancellationToken);

    Task<ScoreChangeable?> GetScoreByIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ScoreChangeable>> GetScoresByPlayerIdAsync(int playerId, CancellationToken cancellationToken);

    Task<ScoreChangeable> UpdateScoreAsync(ScoreChangeable score, CancellationToken cancellationToken);

    #endregion
}
