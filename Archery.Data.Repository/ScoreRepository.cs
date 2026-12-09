using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.Score;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class ScoreRepository(ArcheryContext context) : IScoreRepository
{
    #region Private Members

    private static readonly Expression<Func<Score, ScoreChangeable>> ToModel = score => new ScoreChangeable
    {
        Id = score.Id,
        AnimalNumber = score.AnimalNumber,
        PlayerEventId = score.PlayerEventId,
        Points = score.Points
    };

    private readonly IReadOnlyCollection<int> _validPoints = [0, 4, 6, 8, 10, 12, 14, 16, 18, 20];

    #endregion

    #region Public Methods

    public async Task<ScoreChangeable> AddAsync(ScoreAddable score, CancellationToken cancellationToken)
    {
        await ValidateAsync(score, null, cancellationToken);

        var entity = new Score
        {
            AnimalNumber = score.AnimalNumber,
            PlayerEventId = score.PlayerEventId,
            Points = score.Points
        };

        await context.Scores.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new ScoreChangeable
        {
            Id = entity.Id,
            AnimalNumber = entity.AnimalNumber,
            PlayerEventId = entity.PlayerEventId,
            Points = entity.Points
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.Scores.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Score with id {id} was not found.");

        context.Scores.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken)
        => await context.Scores
            .AsNoTracking()
            .Where(score => score.PlayerEvent!.EventId == eventId)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAndPlayerIdAsync(int eventId, int playerId, CancellationToken cancellationToken)
        => await context.Scores
            .AsNoTracking()
            .Where(score => score.PlayerEvent!.EventId == eventId && score.PlayerEvent.PlayerId == playerId)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<ScoreChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context.Scores
            .AsNoTracking()
            .Select(ToModel)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ScoreChangeable>> GetByPlayerIdAsync(int playerId, CancellationToken cancellationToken)
        => await context.Scores
            .AsNoTracking()
            .Where(score => score.PlayerEvent!.PlayerId == playerId)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<ScoreChangeable> UpdateAsync(ScoreChangeable score, CancellationToken cancellationToken)
    {
        var entity = await context.Scores.FirstOrDefaultAsync(item => item.Id == score.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Score with id {score.Id} could not be updated, due to it was not found.");

        await ValidateAsync(score, score.Id, cancellationToken);

        entity.AnimalNumber = score.AnimalNumber;
        entity.PlayerEventId = score.PlayerEventId;
        entity.Points = score.Points;

        await context.SaveChangesAsync(cancellationToken);
        return score;
    }

    #endregion

    #region Private Methods

    private async Task ValidateAsync(ScoreAddable score, int? id, CancellationToken cancellationToken)
    {
        if (!await context.PlayerEvents.AnyAsync(item => item.Id == score.PlayerEventId, cancellationToken))
        {
            throw new KeyNotFoundException($"Player event with id {score.PlayerEventId} was not found.");
        }

        if (!_validPoints.Contains(score.Points))
        {
            throw new InvalidOperationException($"Not allowed. Points must be {string.Join(",", _validPoints)}.");
        }

        if (await context.Scores.AnyAsync(item => item.PlayerEventId == score.PlayerEventId
            && item.AnimalNumber == score.AnimalNumber && item.Id != id, cancellationToken))
        {
            throw new InvalidOperationException($"A score for animal number {score.AnimalNumber} already exists for player event with id {score.PlayerEventId}.");
        }
    }

    #endregion
}