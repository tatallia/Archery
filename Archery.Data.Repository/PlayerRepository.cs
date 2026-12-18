using Archery.Data.Contract;
using Archery.Data.EF;
using Archery.Data.EF.Entities;
using Archery.Domain.Model.Player;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace Archery.Data.Repository;

public class PlayerRepository(ArcheryContext context) : IPlayerRepository
{
    #region Private Members

    private static readonly Expression<Func<Player, PlayerChangeable>> ToModel = player => new PlayerChangeable
    {
        Id = player.Id,
        Email = player.Email,
        FirstName = player.FirstName,
        LastName = player.LastName,
        NickName = player.NickName
    };

    #endregion

    #region Public Methods

    public async Task<PlayerChangeable> AddAsync(PlayerAddable player, CancellationToken cancellationToken)
    {
        await CheckUniqueProperties(player, cancellationToken);

        var entity = new Player
        {
            Email = player.Email,
            FirstName = player.FirstName,
            LastName = player.LastName,
            NickName = player.NickName
        };

        await context.Players.AddAsync(entity, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return new PlayerChangeable
        {
            Id = entity.Id,
            Email = entity.Email,
            FirstName = entity.FirstName,
            LastName = entity.LastName,
            NickName = entity.NickName
        };
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await context.Players.FirstOrDefaultAsync(player => player.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException($"Player with id {id} was not found.");

        context.Players.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PlayerChangeable>> GetAllAsync(CancellationToken cancellationToken)
        => await context.Players
            .AsNoTracking()
            .Select(ToModel)
            .ToListAsync(cancellationToken);

    public async Task<PlayerChangeable?> GetByIdAsync(int id, CancellationToken cancellationToken)
        => await context.Players
            .AsNoTracking()
            .Select(ToModel)
            .FirstOrDefaultAsync(player => player.Id == id, cancellationToken);

    public async Task<PlayerChangeable> UpdateAsync(PlayerChangeable player, CancellationToken cancellationToken)
    {
        var entity = await context.Players.FirstOrDefaultAsync(p => p.Id == player.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Player with id {player.Id} could not be updated, due to it was not found.");

        await CheckUniqueProperties(player, cancellationToken, isUpdate: true);

        entity.Email = player.Email;
        entity.FirstName = player.FirstName;
        entity.LastName = player.LastName;
        entity.NickName = player.NickName;

        await context.SaveChangesAsync(cancellationToken);
        return player;
    }

    #endregion

    #region Private Methods

    private async Task CheckUniqueProperties(PlayerAddable player, CancellationToken cancellationToken, bool isUpdate = false)
    {
        var label = isUpdate ? "Creating" : "Updating";

        if (await context.Players.AnyAsync(p => p.NickName == player.NickName, cancellationToken))
        {
            throw new InvalidOperationException($"{label} this player is not possible due to duplicate Nickname {player.NickName}.");
        }
        if (await context.Players.AnyAsync(p => p.Email != null && p.Email == player.Email, cancellationToken))
        {
            throw new InvalidOperationException($"{label} this player is not possible due to duplicate Email {player.Email}.");
        }
    }

    #endregion
}