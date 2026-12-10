namespace Archery.Domain.Model.Event;

public class EventBase
{
    #region Public Properties

    public DateTime Date { get; set; }

    public required string Name { get; set; }

    #endregion
}