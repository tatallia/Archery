using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.ArcheryTrail;
using Archery.Domain.Model.Event;
using Archery.Domain.Model.PlayerEvent;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class EventRepository(ArcheryContext context) : IEventRepository
{
    #region Private Members

    private static readonly Expression<Func<Event, EventChangeable>> ToModel = eventEntity => new EventChangeable
    {
        Id = eventEntity.Id,
        Date = eventEntity.Date,
        Name = eventEntity.Name
    };

    #endregion

    #region Public Methods

    public async Task<EventChangeable> AddAsync(EventAddable eventToAdd, CancellationToken cancellationToken)
    {
        if (eventToAdd.ArcheryTrail is null)
        {
            throw new NullReferenceException("Archery Trail is not set to an instance.");
        }
        if (!eventToAdd.Players.Any())
        {
            throw new InvalidOperationException("An event can only be created with players. Ensure to assign some players first.");
        }

        var trail = new ArcheryTrail
        {
            Name = eventToAdd.ArcheryTrail!.Name,
            Location = eventToAdd.ArcheryTrail.Location,
            PostalCode = eventToAdd.ArcheryTrail.PostalCode,
            AnimalCount = eventToAdd.ArcheryTrail.AnimalCount
        };
        var players = eventToAdd.Players.Select(player => new Player
        {
            Email = player.Email,
            FirstName = player.FirstName,
            LastName = player.LastName,
            NickName = player.NickName
        }).ToArray();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.ArcheryTrails.AddAsync(trail, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        await context.Players.AddRangeAsync(players, cancellationToken);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new InvalidOperationException("A player with the same nickname or email already exists.", ex);
        }

        var entity = new Event
        {
            ArcheryTrailId = trail.Id,
            Date = eventToAdd.Date,
            Name = eventToAdd.Name,
            PlayerEvents = [.. players.Select(player => new PlayerEvent { PlayerId = player.Id })]
        };
        await context.Events.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new EventChangeable
        {
            Id = entity.Id,
            Date = entity.Date,
            Name = entity.Name
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.Events.FirstOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Event with id {id} was not found.");

        context.Events.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<EventChangeable>> GetAllAsync(int userId, CancellationToken cancellationToken)
        => await context.Events
            .AsNoTracking()
            .Include(e => e.PlayerEvents)
            .Where(e => e.CreatedByUserId == userId)
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<EventFull?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context.Events
            .AsNoTracking()
            .Include(e => e.ArcheryTrail)
            .Include(e => e.PlayerEvents!)
                .ThenInclude(pe => pe.Player)
            .Where(eventEntity => eventEntity.Id == id)
            .Select(eventEntity => new EventFull
            {
                Id = eventEntity.Id,
                Name = eventEntity.Name,
                Date = eventEntity.Date,

                ArcheryTrail = new ArcheryTrailChangeable
                {
                    Id = eventEntity.ArcheryTrail!.Id,
                    Name = eventEntity.ArcheryTrail!.Name,
                    Location = eventEntity.ArcheryTrail.Location,
                    PostalCode = eventEntity.ArcheryTrail.PostalCode,
                    AnimalCount = eventEntity.ArcheryTrail.AnimalCount
                },

                Players = eventEntity.PlayerEvents!
                    .Select(playerEvent => new EventPlayer
                    {
                        PlayerEventId = playerEvent.Id,
                        Id = playerEvent.Player!.Id,
                        NickName = playerEvent.Player!.NickName,
                        FirstName = playerEvent.Player!.FirstName,
                        LastName = playerEvent.Player!.LastName,
                        Email = playerEvent.Player!.Email
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<EventChangeable> UpdateAsync(EventChangeable eventToUpdate, CancellationToken cancellationToken)
    {
        var entity = await context.Events.FirstOrDefaultAsync(item => item.Id == eventToUpdate.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Event with id {eventToUpdate.Id} could not be updated, due to it was not found.");

        entity.Date = eventToUpdate.Date;
        entity.Name = eventToUpdate.Name;

        await context.SaveChangesAsync(cancellationToken);
        return eventToUpdate;
    }

    #endregion
}