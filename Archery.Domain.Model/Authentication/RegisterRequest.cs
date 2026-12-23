using System.ComponentModel.DataAnnotations;

namespace Archery.Domain.Model.Authentication;

public sealed class RegisterRequest
{
    #region Public Properties

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public required string Email { get; init; }

    [Required]
    [MaxLength(45)]
    public required string FirstName { get; init; }

    [Required]
    [MaxLength(45)]
    public required string LastName { get; init; }

    [Required]
    [StringLength(128, MinimumLength = 12)]
    public required string Password { get; init; }

    #endregion
}