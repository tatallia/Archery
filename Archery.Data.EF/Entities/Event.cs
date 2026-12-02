using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Event
{
    #region Public Properties

    [Required]
    public required ArcheryTrail ArcheryTrail { get; set; }

    public int ArcheryTrailId { get; set; }

    public DateTime Date { get; set; }

    public int Id { get; set; }

    public virtual ICollection<UserEvent>? UserEvents { get; set; }

    #endregion
}