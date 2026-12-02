using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class User
{
    #region Public Properties

    [Required]
    [MaxLength(128)]
    public required string Email { get; set; }

    [Required]
    [MaxLength(45)]
    public required string Firstname { get; set; }

    public int Id { get; set; }

    [Required]
    [MaxLength(45)]
    public required string Lastname { get; set; }

    [Required]
    [MaxLength(45)]
    public required string Nickname { get; set; }

    public virtual ICollection<UserEvent>? UserEvents { get; set; }

    #endregion
}