using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Player : IAmIdentifiableById
{
    #region Public Properties

    [MaxLength(128)]
    public string? Email { get; set; }

    [MaxLength(45)]
    public required string FirstName { get; set; }

    public int Id { get; set; }

    public bool IsDeleted { get; set; }

    [MaxLength(45)]
    public required string LastName { get; set; }

    [MaxLength(45)]
    public required string NickName { get; set; }

    public ICollection<PlayerEvent>? PlayerEvents { get; set; }

    #endregion

    #region Private Classes

    private sealed class Configuration : IEntityTypeConfiguration<Player>
    {
        #region Public Methods

        public void Configure(EntityTypeBuilder<Player> builder)
        {
            builder.HasIndex(p => p.NickName)
                   .IsUnique();

            builder.HasIndex(p => p.Email)
                   .IsUnique();
        }

        #endregion
    }

    #endregion
}