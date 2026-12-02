using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class Target
{
    #region Public Properties

    public int Id { get; set; }

    public int Number { get; set; }

    public int Points { get; set; }

    [Required]
    public required UserEvent UserEvent { get; set; }

    public int UserEventId { get; set; }

    #endregion
}