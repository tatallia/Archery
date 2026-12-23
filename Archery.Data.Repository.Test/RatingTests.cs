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
    public async Task Migration_WithEmptyScores_RoundTripsSchemaAndSeedsRatings()
    {
        // The migration renames the column without converting existing score values.
        await Context.Database.ExecuteSqlRawAsync("DELETE FROM score;");
        var migrator = Context.GetService<IMigrator>();
        await migrator.MigrateAsync("20261209095218_Initial");

        await migrator.MigrateAsync("20261216101728_NormalizeRating");

        var ratings = await Context.Ratings.AsNoTracking().OrderBy(rating => rating.Id).ToListAsync();
        Assert.Equal(Enumerable.Range(1, 10), ratings.Select(rating => rating.Id));
        Assert.Equal([(20, 1), (18, 1), (16, 1), (14, 2), (12, 2), (10, 2), (8, 3), (6, 3), (4, 3), (0, 3)],
            ratings.Select(rating => (rating.Points, rating.ArrowNumber)));
        Assert.Empty(await Context.Scores.AsNoTracking().ToListAsync());
        Assert.Equal(0, await Context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'score' AND column_name = 'points'").SingleAsync());

        await migrator.MigrateAsync("20261209095218_Initial");

        Assert.Equal(0, await Context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = 'rating'").SingleAsync());
        Assert.Equal(0, await Context.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'score' AND column_name = 'rating_id'").SingleAsync());
        await Context.Database.ExecuteSqlRawAsync(
            "INSERT INTO score (id, player_event_id, animal_number, points) VALUES (1, 1, 1, 20);");
        Assert.Equal(20, await Context.Database.SqlQueryRaw<int>("SELECT points AS Value FROM score WHERE id = 1").SingleAsync());
        var exception = await Assert.ThrowsAsync<MySqlException>(() => Context.Database.ExecuteSqlRawAsync(
            "INSERT INTO score (id, player_event_id, animal_number, points) VALUES (2, 1, 2, 3);"));
        Assert.Contains(exception.Number, new[] { 3819, 4025 });
        Assert.Contains("CK_Target_Points", exception.Message);
        Assert.Equal(1, await Context.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM score").SingleAsync());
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