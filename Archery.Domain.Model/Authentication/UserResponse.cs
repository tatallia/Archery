namespace Archery.Domain.Model.Authentication;

public sealed record UserResponse(int Id, string? Email, string? FirstName, string? LastName);