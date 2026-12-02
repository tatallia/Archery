using Archery.Data.EF.Entities;
using Microsoft.EntityFrameworkCore;

namespace Archery.Data.EF;

public class ArcheryContext(DbContextOptions<ArcheryContext> options) : DbContext(options)
{
    #region Public Properties

    public DbSet<ArcheryTrail> ArcheryTrails => Set<ArcheryTrail>();

    public DbSet<Event> Events => Set<Event>();

    public DbSet<Target> Targets => Set<Target>();

    public DbSet<UserEvent> UserEvents => Set<UserEvent>();

    public DbSet<User> Users => Set<User>();

    #endregion

    #region Protected Methods

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>()
            .HasOne(e => e.ArcheryTrail)
            .WithMany(t => t.Events)
            .HasForeignKey(e => e.ArcheryTrailId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<UserEvent>()
            .HasOne(ue => ue.User)
            .WithMany(u => u.UserEvents)
            .HasForeignKey(ue => ue.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<UserEvent>()
            .HasOne(ue => ue.Event)
            .WithMany(e => e.UserEvents)
            .HasForeignKey(ue => ue.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Target>()
            .HasOne(t => t.UserEvent)
            .WithMany(ue => ue.Targets)
            .HasForeignKey(t => t.UserEventId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Nickname)
            .IsUnique();

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        modelBuilder.Entity<UserEvent>()
            .HasIndex(ue => new
            {
                ue.UserId,
                ue.EventId
            })
            .IsUnique();

        modelBuilder.Entity<Target>()
            .HasIndex(t => new
            {
                t.UserEventId,
                t.Number
            })
            .IsUnique();

        base.OnModelCreating(modelBuilder);
    }

    #endregion
}