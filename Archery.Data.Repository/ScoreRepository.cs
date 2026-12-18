using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.Score;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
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
        Points = score.Rating!.Points
    };

    #endregion

    #region Public Methods

    public async Task<ScoreChangeable> AddAsync(ScoreAddable score, CancellationToken cancellationToken)
    {
        var ratingId = await ValidateAsync(score, null, cancellationToken);

        var entity = new Score
        {
            AnimalNumber = score.AnimalNumber,
            PlayerEventId = score.PlayerEventId,
            RatingId = ratingId
        };

        await context.Scores.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new ScoreChangeable
        {
            Id = entity.Id,
            AnimalNumber = entity.AnimalNumber,
            PlayerEventId = entity.PlayerEventId,
            Points = score.Points
        };
    }

    public async Task AddForEventAsync(int eventId, EventScoresAddable eventScores, CancellationToken cancellationToken)
    {
        var scores = await ValidateAndMapScoresAsync(eventScores, cancellationToken);
        var playerEventIds = await ValidateEventAndPlayersAsync(eventId, scores, cancellationToken);

        await EnsureScoresDoNotExistAsync(playerEventIds, scores, cancellationToken);
        await context.Scores.AddRangeAsync(scores, cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new InvalidOperationException("A score for a player event and animal already exists.", ex);
        }
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.Scores.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Score with id {id} was not found.");

        context.Scores.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAndPlayerIdAsync(int eventId, int playerId, CancellationToken cancellationToken)
        => await context.Scores
            .AsNoTracking()
            .Where(score => score.PlayerEvent!.EventId == eventId && score.PlayerEvent.PlayerId == playerId)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ScoreChangeable>> GetByEventIdAsync(int eventId, CancellationToken cancellationToken)
            => await context.Scores
            .AsNoTracking()
            .Where(score => score.PlayerEvent!.EventId == eventId)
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

        var ratingId = await ValidateAsync(score, score.Id, cancellationToken);

        entity.AnimalNumber = score.AnimalNumber;
        entity.PlayerEventId = score.PlayerEventId;
        entity.RatingId = ratingId;

        await context.SaveChangesAsync(cancellationToken);
        return score;
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// Checks the database for scores with the same player event and animal number as any requested score.
    /// Throws an <see cref="InvalidOperationException"/> if a matching score already exists.
    /// </summary>
    private async Task EnsureScoresDoNotExistAsync(int[] playerEventIds, IReadOnlyList<Score> scores, CancellationToken cancellationToken)
    {
        var existingScores = await context.Scores
            .Where(score => playerEventIds.Contains(score.PlayerEventId))
            .Select(score => new { score.PlayerEventId, score.AnimalNumber })
            .ToListAsync(cancellationToken);

        var existingPairs = existingScores
            .Select(score => (score.PlayerEventId, score.AnimalNumber))
            .ToHashSet();

        if (scores.Any(score => existingPairs.Contains(
            (score.PlayerEventId, score.AnimalNumber))))
        {
            throw new InvalidOperationException("A score for a player at this event and animal already exists.");
        }
    }

    /// <summary>
    /// Validates the batch structure, player event IDs, positive animal numbers and allowed points,
    /// then converts the request into score entities. Rejects duplicate player event and animal pairs
    /// within the request. Ratings are resolved without saving data.
    /// </summary>
    private async Task<List<Score>> ValidateAndMapScoresAsync(EventScoresAddable eventScores, CancellationToken cancellationToken)
    {
        if (eventScores.PlayerEvents is null || eventScores.PlayerEvents.Count == 0)
        {
            throw new ArgumentException("At least one player event is required.");
        }

        if (eventScores.PlayerEvents.Any(item =>
            item is null || item.Scores is null || item.Scores.Count == 0))
        {
            throw new ArgumentException("Each player event must contain scores.");
        }

        if (eventScores.PlayerEvents.Any(item => item.PlayerEventId <= 0))
        {
            throw new ArgumentException("Player event IDs must be positive.");
        }

        if (eventScores.PlayerEvents.Any(item =>
            item.Scores.Any(score => score is null || score.AnimalNumber <= 0)))
        {
            throw new ArgumentException("Each score must have a positive animal number.");
        }

        var ratings = await context.Ratings.AsNoTracking()
            .ToDictionaryAsync(rating => rating.Points, rating => rating.Id, cancellationToken);
        if (eventScores.PlayerEvents
            .SelectMany(item => item.Scores)
            .Any(score => !ratings.ContainsKey(score.Points)))
        {
            throw new ArgumentException($"Points must be {string.Join(", ", ratings.Keys.Order())}.");
        }

        var scores = eventScores.PlayerEvents
            .SelectMany(playerEvent => playerEvent.Scores.Select(score => new Score
            {
                PlayerEventId = playerEvent.PlayerEventId,
                AnimalNumber = score.AnimalNumber,
                RatingId = ratings[score.Points]
            }))
            .ToList();

        if (scores
            .GroupBy(score => new { score.PlayerEventId, score.AnimalNumber })
            .Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException("The request contains duplicate scores for a player at the same event and animal.");
        }

        return scores;
    }

    /// <summary>
    /// Validates a single score by checking that its player event exists, its points are allowed,
    /// and no other score has the same player event and animal number. The supplied ID is excluded
    /// from the duplicate check when updating an existing score.
    /// </summary>
    private async Task<int> ValidateAsync(ScoreAddable score, int? id, CancellationToken cancellationToken)
    {
        if (!await context.PlayerEvents.AnyAsync(item => item.Id == score.PlayerEventId, cancellationToken))
        {
            throw new KeyNotFoundException($"Player event with id {score.PlayerEventId} was not found.");
        }

        var ratingId = await context.Ratings
            .Where(rating => rating.Points == score.Points)
            .Select(rating => (int?)rating.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (ratingId is null)
        {
            var validPoints = await context.Ratings.OrderBy(rating => rating.Points)
                .Select(rating => rating.Points).ToListAsync(cancellationToken);
            throw new InvalidOperationException($"Not allowed. Points must be {string.Join(",", validPoints)}.");
        }

        if (await context.Scores.AnyAsync(item => item.PlayerEventId == score.PlayerEventId
            && item.AnimalNumber == score.AnimalNumber && item.Id != id, cancellationToken))
        {
            throw new InvalidOperationException($"A score for animal number {score.AnimalNumber} already exists for player event with id {score.PlayerEventId}.");
        }

        return ratingId.Value;
    }

    /// <summary>
    /// Checks that the event exists, no score exceeds its trail's animal count, and every referenced
    /// player event belongs to it. Returns the distinct player event IDs for subsequent conflict checks.
    /// </summary>
    private async Task<int[]> ValidateEventAndPlayersAsync(int eventId, IReadOnlyList<Score> scores, CancellationToken cancellationToken)
    {
        var animalCount = await context.Events
            .Where(item => item.Id == eventId)
            .Select(item => (int?)item.ArcheryTrail!.AnimalCount)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException($"Event with id {eventId} was not found.");

        if (scores.Any(score => score.AnimalNumber > animalCount))
        {
            throw new ArgumentException($"Animal numbers must not exceed the trail's animal count of {animalCount}.");
        }

        var playerEventIds = scores
            .Select(score => score.PlayerEventId)
            .Distinct()
            .ToArray();

        var matchingCount = await context.PlayerEvents
            .CountAsync(item => item.EventId == eventId
                && playerEventIds.Contains(item.Id), cancellationToken);

        if (matchingCount != playerEventIds.Length)
        {
            throw new ArgumentException("All player events must exist and belong to the specified event.");
        }

        return playerEventIds;
    }

    #endregion
}