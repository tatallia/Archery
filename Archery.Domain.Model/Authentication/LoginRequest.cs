using System.ComponentModel.DataAnnotations;

namespace Archery.Domain.Model.Authentication;

public sealed class LoginRequest
{
    #region Public Properties

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public required string Email { get; init; }

    [Required]
    [MaxLength(128)]
    public required string Password { get; init; }

    #endregion
}