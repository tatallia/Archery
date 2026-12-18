namespace Archery.Domain.Model.Player;

public class PlayerAddable
{
    #region Public Properties

    public string? Email { get; set; }

    public required string FirstName { get; set; }

    public required string LastName { get; set; }

    public required string NickName { get; set; }

    #endregion
}