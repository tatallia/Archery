using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class PlayerEvent : IAmIdentifiableById
{
    #region Public Properties

    public Event? Event { get; set; }

    public int EventId { get; set; }

    public int Id { get; set; }

    public Player? Player { get; set; }

    public int PlayerId { get; set; }

    public ICollection<Score>? Targets { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<PlayerEvent>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<PlayerEvent> builder)
        {
            builder.HasOne(pe => pe.Player)
                   .WithMany(p => p.PlayerEvents)
                   .HasForeignKey(pe => pe.PlayerId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(pe => pe.Event)
                   .WithMany(p => p.PlayerEvents)
                   .HasForeignKey(pe => pe.EventId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(pe => new { pe.PlayerId, pe.EventId })
                   .IsUnique();
        }

        #endregion
    }

    #endregion
}