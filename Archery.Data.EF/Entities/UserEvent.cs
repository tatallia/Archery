using Microsoft.EntityFrameworkCore;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class UserEvent
{
    #region Public Properties

    public required Event Event { get; set; }

    public int EventId { get; set; }

    public int Id { get; set; }

    public ICollection<Target>? Targets { get; set; }

    public User? User { get; set; }

    public int? UserId { get; set; }

    #endregion
}