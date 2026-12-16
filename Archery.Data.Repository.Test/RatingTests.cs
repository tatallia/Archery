using Archery.Data.EF.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;

namespace Archery.Data.Repository.Test;

[Trait("Category", "Integration")]
public sealed class RatingTests : RepositoryTestsBase
{
    #region Public Methods

    [Fact]
    public async Task Migration_PreservesEveryPointValueAndScoreIdentityInBothDirections()
    {
        var migrator = Context.GetService<IMigrator>();
        await migrator.MigrateAsync("20261209095218_Initial");
        await Context.Database.ExecuteSqlRawAsync("DELETE FROM score;");
        await Context.Database.ExecuteSqlRawAsync(
            "INSERT INTO score (id, player_event_id, animal_number, points) VALUES " +
            "(1, 1, 1, 20), (2, 1, 2, 18), (3, 1, 3, 16), (4, 1, 4, 14), (5, 1, 5, 12), " +
            "(6, 1, 6, 10), (7, 1, 7, 8), (8, 1, 8, 6), (9, 1, 9, 4), (10, 1, 10, 0), (11, 1, 11, 20);");
        var expectedPoints = new[] { 20, 18, 16, 14, 12, 10, 8, 6, 4, 0, 20 };

        await migrator.MigrateAsync();

        var scores = await Context.Scores.AsNoTracking().Include(score => score.Rating).OrderBy(score => score.Id).ToListAsync();
        Assert.Equal(expectedPoints, scores.Select(score => score.Rating!.Points));
        Assert.Equal(Enumerable.Range(1, 11), scores.Select(score => score.Id));
        Assert.Equal(Enumerable.Range(1, 11), scores.Select(score => score.AnimalNumber));
        Assert.All(scores, score => Assert.Equal(1, score.PlayerEventId));
        Assert.Equal(scores[0].RatingId, scores[10].RatingId);
        Assert.Equal(10, await Context.Ratings.CountAsync());

        await migrator.MigrateAsync("20261209095218_Initial");

        Assert.Equal(expectedPoints, await Context.Database.SqlQueryRaw<int>("SELECT points AS Value FROM score ORDER BY id").ToListAsync());
        Assert.Equal(Enumerable.Range(1, 11), await Context.Database.SqlQueryRaw<int>("SELECT id AS Value FROM score ORDER BY id").ToListAsync());
        Assert.Equal(Enumerable.Range(1, 11), await Context.Database.SqlQueryRaw<int>("SELECT animal_number AS Value FROM score ORDER BY id").ToListAsync());
        Assert.Equal(Enumerable.Repeat(1, 11), await Context.Database.SqlQueryRaw<int>("SELECT player_event_id AS Value FROM score ORDER BY id").ToListAsync());
    }

    [Theory]
    [InlineData(20, 22, 1)]
    [InlineData(20, 20, 2)]
    [InlineData(0, 0, 0)]
    public async Task Rating_InvalidPointsOrArrowNumber_IsRejected(int existingPoints, int points, int arrowNumber)
    {
        var rating = await Context.Ratings.SingleAsync(rating => rating.Points == existingPoints);
        var originalArrowNumber = rating.ArrowNumber;
        rating.Points = points;
        rating.ArrowNumber = arrowNumber;
        var errorNumbers = new[] { 3819, 4025 };

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync());
        var databaseException = Assert.IsType<MySqlException>(exception.InnerException);
        // MySQL and MariaDB use different error numbers for CHECK constraint violations.

        Assert.Contains(databaseException.Number, errorNumbers);
        Assert.Contains("CK_Rating_Points_ArrowNumber", databaseException.Message);
        Context.ChangeTracker.Clear();
        var persisted = await Context.Ratings.AsNoTracking().SingleAsync(item => item.Id == rating.Id);
        Assert.Equal((existingPoints, originalArrowNumber), (persisted.Points, persisted.ArrowNumber));
        Assert.Equal(10, await Context.Ratings.CountAsync());
    }

    [Fact]
    public async Task Rating_UsedByScore_CannotBeDeleted()
    {
        var rating = await Context.Ratings.SingleAsync(rating => rating.Points == 16);
        Context.Ratings.Remove(rating);

        await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync());
        Context.ChangeTracker.Clear();
        Assert.Equal(10, await Context.Ratings.CountAsync());
        Assert.Equal(246, await Context.Scores.CountAsync());
    }

    [Fact]
    public async Task Ratings_AreSeededAndSharedByScores()
    {
        var ratings = await Context.Ratings.AsNoTracking().OrderBy(rating => rating.Id).ToListAsync();

        Assert.Equal([(20, 1), (18, 1), (16, 1), (14, 2), (12, 2), (10, 2), (8, 3), (6, 3), (4, 3), (0, 3)],
            ratings.Select(rating => (rating.Points, rating.ArrowNumber)));
        var scores = await Context.Scores.AsNoTracking().Include(score => score.Rating).ToListAsync();
        Assert.Equal(246, scores.Count);
        Assert.All(scores, score => Assert.Equal(score.RatingId, score.Rating!.Id));
        Assert.True(scores.Count(score => score.Rating!.Points == 14) > 1);
        Assert.Single(scores.Where(score => score.Rating!.Points == 14).Select(score => score.RatingId).Distinct());
        Assert.Equal(0, await Context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'score' AND column_name = 'points'").SingleAsync());
    }

    [Fact]
    public async Task Score_UnknownRating_IsRejectedByForeignKey()
    {
        Context.Scores.Add(new Score { PlayerEventId = 6, AnimalNumber = 25, RatingId = 999 });

        await Assert.ThrowsAsync<DbUpdateException>(() => Context.SaveChangesAsync());
        Context.ChangeTracker.Clear();
        Assert.Equal(246, await Context.Scores.CountAsync());
        Assert.Equal(10, await Context.Ratings.CountAsync());
    }

    #endregion
}