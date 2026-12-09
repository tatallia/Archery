using Archery.Data.Contract;
using Archery.Domain.Contract;
using Archery.Domain.Model.Score;

namespace Archery.Domain.Logic;

public class ScoreService(IScoreRepository repository) : IScoreService
{
    #region Public Methods

    public Task<ScoreChangeable> CreateScoreAsync(ScoreAddable score, CancellationToken cancellationToken)
        => repository.AddAsync(score, cancellationToken);

    public Task CreateScoresForEventAsync(int eventId, EventScoresAddable eventScores, CancellationToken cancellationToken)
        => repository.AddForEventAsync(eventId, eventScores, cancellationToken);

    public Task DeleteScoreAsync(int id, CancellationToken cancellationToken)
        => repository.DeleteAsync(id, cancellationToken);

    public Task<IReadOnlyList<ScoreChangeable>> GetScoresByEventIdAsync(int eventId, CancellationToken cancellationToken)
        => repository.GetByEventIdAsync(eventId, cancellationToken);

    public Task<IReadOnlyList<ScoreChangeable>> GetScoresByEventIdAndPlayerIdAsync(int eventId, int playerId, CancellationToken cancellationToken)
        => repository.GetByEventIdAndPlayerIdAsync(eventId, playerId, cancellationToken);

    public Task<ScoreChangeable?> GetScoreByIdAsync(int id, CancellationToken cancellationToken)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<ScoreChangeable>> GetScoresByPlayerIdAsync(int playerId, CancellationToken cancellationToken)
        => repository.GetByPlayerIdAsync(playerId, cancellationToken);

    public Task<ScoreChangeable> UpdateScoreAsync(ScoreChangeable score, CancellationToken cancellationToken)
        => repository.UpdateAsync(score, cancellationToken);

    #endregion
}
