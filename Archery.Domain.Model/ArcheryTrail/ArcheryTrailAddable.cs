namespace Archery.Domain.Model.ArcheryTrail;

public class ArcheryTrailAddable
{
    #region Public Properties

    public int AnimalCount { get; set; }

    public required string Location { get; set; }

    public required string Name { get; set; }

    public required string PostalCode { get; set; }

    #endregion
}