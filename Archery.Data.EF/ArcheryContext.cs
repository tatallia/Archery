using Archery.Data.EF.Entities;
using Archery.Data.EF.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Archery.Data.EF;

public class ArcheryContext(DbContextOptions<ArcheryContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>(options)
{
    #region Public Properties

    public DbSet<ArcheryTrail> ArcheryTrails => Set<ArcheryTrail>();

    public DbSet<Event> Events => Set<Event>();

    public DbSet<PlayerEvent> PlayerEvents => Set<PlayerEvent>();

    public DbSet<Player> Players => Set<Player>();

    public DbSet<Rating> Ratings => Set<Rating>();

    public DbSet<Score> Scores => Set<Score>();

    #endregion

    #region Protected Methods

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // EF core uses entity name instead of DbSets name
        configurationBuilder.Conventions.Remove<TableNameFromDbSetConvention>();

        // stores all enums in database as string values
        configurationBuilder.Properties<Enum>().HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // best way to have standardized table names
        modelBuilder.ConfigureIdentityTableNames();

        // searches all IEntityTypeConfiguration<T> classes and gets configuration from there
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ArcheryContext).Assembly);
    }

    #endregion
}