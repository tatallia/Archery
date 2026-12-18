using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Rating : IAmIdentifiableById
{
    #region Public Properties

    public int ArrowNumber { get; set; }

    public int Id { get; set; }

    public int Points { get; set; }

    public ICollection<Score>? Scores { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<Rating>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<Rating> builder)
        {
            builder.HasIndex(rating => new { rating.ArrowNumber, rating.Points }).IsUnique();
            builder.ToTable(table => table.HasCheckConstraint(
                "CK_Rating_Points_ArrowNumber",
                "(arrow_number = 1 AND points IN (20, 18, 16)) OR " +
                "(arrow_number = 2 AND points IN (14, 12, 10)) OR " +
                "(arrow_number = 3 AND points IN (8, 6, 4, 0))"));

            builder.HasData(
                new Rating { Id = 1, ArrowNumber = 1, Points = 20 },
                new Rating { Id = 2, ArrowNumber = 1, Points = 18 },
                new Rating { Id = 3, ArrowNumber = 1, Points = 16 },
                new Rating { Id = 4, ArrowNumber = 2, Points = 14 },
                new Rating { Id = 5, ArrowNumber = 2, Points = 12 },
                new Rating { Id = 6, ArrowNumber = 2, Points = 10 },
                new Rating { Id = 7, ArrowNumber = 3, Points = 8 },
                new Rating { Id = 8, ArrowNumber = 3, Points = 6 },
                new Rating { Id = 9, ArrowNumber = 3, Points = 4 },
                new Rating { Id = 10, ArrowNumber = 3, Points = 0 });
        }

        #endregion
    }

    #endregion
}