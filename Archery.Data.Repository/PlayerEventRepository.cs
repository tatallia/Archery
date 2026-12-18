using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.PlayerEvent;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class PlayerEventRepository(ArcheryContext context) : IPlayerEventRepository
{
    #region Private Members

    private static readonly Expression<Func<PlayerEvent, PlayerEventChangeable>> ToModel = playerEvent => new PlayerEventChangeable
    {
        Id = playerEvent.Id,
        EventId = playerEvent.EventId,
        PlayerId = playerEvent.PlayerId
    };

    #endregion

    #region Public Methods

    public async Task<PlayerEventChangeable> AddAsync(PlayerEventAddable playerEvent, CancellationToken cancellationToken)
    {
        await ValidateAsync(playerEvent, null, cancellationToken);

        var entity = new PlayerEvent
        {
            EventId = playerEvent.EventId,
            PlayerId = playerEvent.PlayerId
        };

        await context.PlayerEvents.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new PlayerEventChangeable
        {
            Id = entity.Id,
            EventId = entity.EventId,
            PlayerId = entity.PlayerId
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.PlayerEvents.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Player event with id {id} was not found.");

        context.PlayerEvents.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlayerEventChangeable>> GetAllAsync(CancellationToken cancellationToken)
        => await context.PlayerEvents
            .AsNoTracking()
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<PlayerEventChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context.PlayerEvents
            .AsNoTracking()
            .Select(ToModel)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<PlayerEventChangeable> UpdateAsync(PlayerEventChangeable playerEvent, CancellationToken cancellationToken)
    {
        var entity = await context.PlayerEvents.FirstOrDefaultAsync(item => item.Id == playerEvent.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Player event with id {playerEvent.Id} could not be updated, due to it was not found.");

        await ValidateAsync(playerEvent, playerEvent.Id, cancellationToken);

        entity.EventId = playerEvent.EventId;
        entity.PlayerId = playerEvent.PlayerId;

        await context.SaveChangesAsync(cancellationToken);
        return playerEvent;
    }

    #endregion

    #region Private Methods

    private async Task ValidateAsync(PlayerEventAddable playerEvent, int? id, CancellationToken cancellationToken)
    {
        if (!await context.Players.AnyAsync(player => player.Id == playerEvent.PlayerId, cancellationToken))
        {
            throw new KeyNotFoundException($"Player with id {playerEvent.PlayerId} was not found.");
        }

        if (!await context.Events.AnyAsync(item => item.Id == playerEvent.EventId, cancellationToken))
        {
            throw new KeyNotFoundException($"Event with id {playerEvent.EventId} was not found.");
        }

        if (await context.PlayerEvents.AnyAsync(item => item.PlayerId == playerEvent.PlayerId
            && item.EventId == playerEvent.EventId && item.Id != id, cancellationToken))
        {
            throw new InvalidOperationException($"Player with id {playerEvent.PlayerId} is already registered for event with id {playerEvent.EventId}.");
        }
    }

    #endregion
}
