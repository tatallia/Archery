using Archery.Domain.Model.Player;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class PlayerRepositoryTests : RepositoryTestsBase
{
    #region Private Properties

    private PlayerRepository Repository => new(Context);

    #endregion

    #region Public Methods

    [Fact]
    public async Task CreateAndUpdate_PersistAllFields()
    {
        var input = new PlayerAddable { FirstName = "Test", LastName = "Player", NickName = "TestPlayer3", Email = "test@example.com" };
        var created = await Repository.AddAsync(input, CancellationToken.None);

        Assert.True(created.Id > 7);
        Assert.Equal((input.FirstName, input.LastName, input.NickName, input.Email),
            (created.FirstName, created.LastName, created.NickName, created.Email));
        Context.ChangeTracker.Clear();
        var loaded = await Repository.GetByIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(loaded);
        Assert.Equal((created.Id, input.FirstName, input.LastName, input.NickName, input.Email),
            (loaded.Id, loaded.FirstName, loaded.LastName, loaded.NickName, loaded.Email));

        loaded.FirstName = "Updated";
        loaded.LastName = "Name";
        loaded.NickName = "UpdatedPlayer";
        loaded.Email = null;
        var updated = await Repository.UpdateAsync(loaded, CancellationToken.None);
        Assert.Equal((created.Id, "Updated", "Name", "UpdatedPlayer", (string?)null),
            (updated.Id, updated.FirstName, updated.LastName, updated.NickName, updated.Email));
        Context.ChangeTracker.Clear();
        var persisted = await Context.Players.AsNoTracking().SingleAsync(player => player.Id == created.Id);
        Assert.Equal((created.Id, "Updated", "Name", "UpdatedPlayer", (string?)null),
            (persisted.Id, persisted.FirstName, persisted.LastName, persisted.NickName, persisted.Email));
    }

    [Fact]
    public async Task Delete_PlayerWithEventHistory_DeletesPlayerAndCascadesHistory()
    {
        await Repository.DeleteAsync(1, CancellationToken.None);

        Context.ChangeTracker.Clear();
        Assert.False(await Context.Players.AnyAsync(player => player.Id == 1));
        var playerEventIds = await Context.PlayerEvents.OrderBy(playerEvent => playerEvent.Id).Select(playerEvent => playerEvent.Id).ToArrayAsync();
        Assert.Equal([2, 3, 4, 5, 7, 8, 9], playerEventIds);
        Assert.Equal(192, await Context.Scores.CountAsync());
        Assert.False(await Context.Scores.AnyAsync(score => score.PlayerEventId == 1 || score.PlayerEventId == 6));
        Assert.Equal(2, await Context.Events.CountAsync());
        Assert.Null(await Repository.GetByIdAsync(1, CancellationToken.None));
        var players = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal([2, 3, 4, 5, 6, 7], [.. players.Select(player => player.Id).Order()]);
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.DeleteAsync(1, CancellationToken.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(
            new PlayerChangeable { Id = 1, FirstName = "Test", LastName = "Player", NickName = "TestPlayer2" }, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_PlayerWithoutEventHistory_DeletesOnlyPlayer()
    {
        await Repository.DeleteAsync(6, CancellationToken.None);

        Context.ChangeTracker.Clear();
        Assert.False(await Context.Players.AnyAsync(player => player.Id == 6));
        Assert.Equal(6, await Context.Players.CountAsync());
        Assert.Equal(9, await Context.PlayerEvents.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Fact]
    public async Task ReadAndMutate_UnknownPlayer()
    {
        var players = await Repository.GetAllAsync(CancellationToken.None);
        Assert.Equal([1, 2, 3, 4, 5, 6, 7], [.. players.Select(player => player.Id).Order()]);
        var player = await Repository.GetByIdAsync(6, CancellationToken.None);
        Assert.NotNull(player);
        Assert.Equal((6, "Jonas", "Pichler", "Jo", (string?)null),
            (player.Id, player.FirstName, player.LastName, player.NickName, player.Email));
        var seventhPlayer = await Repository.GetByIdAsync(7, CancellationToken.None);
        Assert.NotNull(seventhPlayer);
        Assert.Equal((7, "Erich", "Hauser", "ArcheryHunter", (string?)null),
            (seventhPlayer.Id, seventhPlayer.FirstName, seventhPlayer.LastName, seventhPlayer.NickName, seventhPlayer.Email));
        Assert.Null(await Repository.GetByIdAsync(999, CancellationToken.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.DeleteAsync(999, CancellationToken.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => Repository.UpdateAsync(
            new PlayerChangeable { Id = 999, FirstName = "Test", LastName = "Player", NickName = "TestPlayer1" }, CancellationToken.None));
        Assert.Equal(7, await Context.Players.CountAsync());
    }

    #endregion
}