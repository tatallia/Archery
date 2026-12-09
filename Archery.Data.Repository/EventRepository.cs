using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Event;
using Archery.Domain.Model.PlayerEvent;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class EventRepository(ArcheryContext context) : IEventRepository
{
    #region Private Members

    private static readonly Expression<Func<Event, EventChangeable>> ToModel = eventEntity => new EventChangeable
    {
        Id = eventEntity.Id,
        ArcheryTrailId = eventEntity.ArcheryTrailId,
        Date = eventEntity.Date,
        Name = eventEntity.Name
    };

    #endregion

    #region Public Methods

    public async Task<EventChangeable> AddAsync(EventAddable eventToAdd, CancellationToken cancellationToken)
    {
        await EnsureTrailExistsAsync(eventToAdd.ArcheryTrailId, cancellationToken);

        var playerIds = eventToAdd.PlayerIds;

        if (playerIds.Distinct().Count() != playerIds.Count)
        {
            throw new InvalidOperationException("A player cannot be added to the same event more than once.");
        }

        var existingPlayerIds = await context.Players
            .Where(player => playerIds.Contains(player.Id))
            .Select(player => player.Id)
            .ToListAsync(cancellationToken);

        var missingPlayerIds = playerIds.Except(existingPlayerIds).ToArray();

        if (missingPlayerIds.Length > 0)
        {
            throw new KeyNotFoundException($"Players with the following ids were not found: {string.Join(", ", missingPlayerIds)}.");
        }

        var entity = new Event
        {
            ArcheryTrailId = eventToAdd.ArcheryTrailId,
            Date = eventToAdd.Date,
            Name = eventToAdd.Name,
            PlayerEvents = [.. playerIds
                .Select(playerId => new PlayerEvent
                {
                    PlayerId = playerId
                })]
        };

        await context.Events.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new EventChangeable
        {
            Id = entity.Id,
            ArcheryTrailId = entity.ArcheryTrailId,
            Date = entity.Date,
            Name = entity.Name,
            PlayerIds = playerIds
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.Events.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Event with id {id} was not found.");

        context.Events.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EventChangeable>> GetAllAsync(CancellationToken cancellationToken)
        => await context.Events
            .AsNoTracking()
            .Include(e => e.PlayerEvents)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<EventChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context.Events
            .AsNoTracking()
            .Where(eventEntity => eventEntity.Id == id)
            .Select(eventEntity => new EventCore
            {
                Id = eventEntity.Id,
                Name = eventEntity.Name,
                Date = eventEntity.Date,
                ArcheryTrailId = eventEntity.ArcheryTrailId,

                ArcheryTrail = new ArcheryTrailChangeable
                {
                    Id = eventEntity.ArcheryTrail!.Id,
                    Name = eventEntity.ArcheryTrail.Name,
                    Location = eventEntity.ArcheryTrail.Location,
                    PostalCode = eventEntity.ArcheryTrail.PostalCode,
                    AnimalCount = eventEntity.ArcheryTrail.AnimalCount
                },

                PlayerEvents = eventEntity.PlayerEvents!
                    .Select(playerEvent => new PlayerEventChangeable
                    {
                        Id = playerEvent.Id,
                        EventId = playerEvent.EventId,
                        PlayerId = playerEvent.PlayerId
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<EventChangeable> UpdateAsync(EventChangeable eventToUpdate, CancellationToken cancellationToken)
    {
        var entity = await context.Events.FirstOrDefaultAsync(item => item.Id == eventToUpdate.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Event with id {eventToUpdate.Id} could not be updated, due to it was not found.");

        await EnsureTrailExistsAsync(eventToUpdate.ArcheryTrailId, cancellationToken);

        entity.ArcheryTrailId = eventToUpdate.ArcheryTrailId;
        entity.Date = eventToUpdate.Date;
        entity.Name = eventToUpdate.Name;

        await context.SaveChangesAsync(cancellationToken);
        return eventToUpdate;
    }

    #endregion

    #region Private Methods

    private async Task EnsureTrailExistsAsync(int id, CancellationToken cancellationToken)
    {
        if (!await context.ArcheryTrails.AnyAsync(trail => trail.Id == id, cancellationToken))
        {
            throw new KeyNotFoundException($"Archery Trail with id {id} was not found.");
        }
    }

    #endregion
}