using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.ArcheryTrail;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class ArcheryTrailRepository(ArcheryContext context) : IArcheryTrailRepository
{
    #region Private Members

    private static readonly Expression<Func<ArcheryTrail, ArcheryTrailChangeable>> ToModel = trail => new ArcheryTrailChangeable
    {
        Id = trail.Id,
        Name = trail.Name,
        Location = trail.Location,
        PostalCode = trail.PostalCode,
        AnimalCount = trail.AnimalCount
    };

    #endregion

    #region Public Methods

    public async Task<ArcheryTrailChangeable> AddAsync(ArcheryTrailAddable trail, CancellationToken cancellationToken = default)
    {
        var entity = new ArcheryTrail
        {
            Name = trail.Name,
            Location = trail.Location,
            PostalCode = trail.PostalCode,
            AnimalCount = trail.AnimalCount
        };

        await context.ArcheryTrails.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new ArcheryTrailChangeable
        {
            Id = entity.Id,
            Name = entity.Name,
            Location = entity.Location,
            PostalCode = entity.PostalCode,
            AnimalCount = entity.AnimalCount
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.ArcheryTrails.FirstOrDefaultAsync(trail => trail.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Archery Trail with id {id} was not found.");

        if (await context.Events.AnyAsync(item => item.ArcheryTrailId == id, cancellationToken))
        {
            throw new InvalidOperationException("Deleting the requested archery trail is not possible, due to it is used in existing events");
        }

        context.ArcheryTrails.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ArcheryTrailChangeable>> GetAllAsync(CancellationToken cancellationToken)
        => await context
            .ArcheryTrails
            .AsNoTracking()
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<ArcheryTrailChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context
            .ArcheryTrails
            .AsNoTracking()
            .Select(ToModel)
            .FirstOrDefaultAsync(trail => trail.Id == id, cancellationToken);

    public async Task<ArcheryTrailChangeable> UpdateAsync(ArcheryTrailChangeable trail, CancellationToken cancellationToken)
    {
        var existingEntity = await context.ArcheryTrails.FirstOrDefaultAsync(t => t.Id == trail.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Archery Trail with id {trail.Id} could not be updated, due to it was not found.");

        existingEntity.Name = trail.Name;
        existingEntity.Location = trail.Location;
        existingEntity.PostalCode = trail.PostalCode;
        existingEntity.AnimalCount = trail.AnimalCount;

        await context.SaveChangesAsync(cancellationToken);
        return trail;
    }

    #endregion
}