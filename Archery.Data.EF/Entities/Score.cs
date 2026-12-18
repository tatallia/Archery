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

    public Rating? Rating { get; set; }

    public int RatingId { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<Score>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<Score> builder)
        {
            builder.HasOne(t => t.PlayerEvent)
                   .WithMany(pe => pe.Scores)
                   .HasForeignKey(t => t.PlayerEventId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(t => new { t.PlayerEventId, t.AnimalNumber })
                   .IsUnique();

            builder.HasOne(t => t.Rating)
                   .WithMany(rating => rating.Scores)
                   .HasForeignKey(t => t.RatingId)
                   .OnDelete(DeleteBehavior.Restrict);
        }

        #endregion
    }

    #endregion
}