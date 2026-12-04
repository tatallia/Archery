using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Score : IAmIdentifiableById
{
    #region Public Properties

    public int AnimalNumber { get; set; }

    public int Id { get; set; }

    public PlayerEvent? PlayerEvent { get; set; }

    public int PlayerEventId { get; set; }

    public int Points { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<Score>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<Score> builder)
        {
            builder.HasOne(t => t.PlayerEvent)
                   .WithMany(pe => pe.Targets)
                   .HasForeignKey(t => t.PlayerEventId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(t => new { t.PlayerEventId, t.AnimalNumber })
                   .IsUnique();

            builder.ToTable(t => t.HasCheckConstraint(
                "CK_Target_Points",
                "Points IN (0, 4, 6, 8, 10, 12, 14, 16, 18, 20)"));
        }

        #endregion
    }

    #endregion
}