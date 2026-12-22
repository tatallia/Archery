using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

public class ApplicationUser : IdentityUser<int>
{
    #region Public Properties

    public ICollection<Event> CreatedEvents { get; set; } = [];

    [MaxLength(45)]
    public string? FirstName { get; set; }

    [MaxLength(45)]
    public string? LastName { get; set; }

    #endregion
}