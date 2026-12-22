using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Event : IAmIdentifiableById
{
    #region Public Properties

    public ArcheryTrail? ArcheryTrail { get; set; }

    public int ArcheryTrailId { get; set; }

    public ApplicationUser? CreatedByUser { get; set; }

    public int? CreatedByUserId { get; set; }

    public DateTime Date { get; set; }

    public int Id { get; set; }

    [MaxLength(100)]
    public required string Name { get; set; }

    public ICollection<PlayerEvent>? PlayerEvents { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<Event>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<Event> builder)
        {
            builder.HasOne(e => e.CreatedByUser)
                   .WithMany(t => t.CreatedEvents)
                   .HasForeignKey(e => e.CreatedByUserId)
                   .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(e => e.ArcheryTrail)
                   .WithMany(t => t.Events)
                   .HasForeignKey(e => e.ArcheryTrailId)
                   .OnDelete(DeleteBehavior.Restrict);
        }

        #endregion
    }

    #endregion
}