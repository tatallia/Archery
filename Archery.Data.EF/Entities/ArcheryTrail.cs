using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class ArcheryTrail
{
    #region Public Properties

    public int AnimalCount { get; set; }

    public virtual ICollection<Event>? Events { get; set; }

    public int Id { get; set; }

    [Required]
    [MaxLength(45)]
    public required string Location { get; set; }

    [Required]
    [MaxLength(45)]
    public required string Name { get; set; }

    [Required]
    [MaxLength(45)]
    public required string PostalCode { get; set; }

    #endregion
}