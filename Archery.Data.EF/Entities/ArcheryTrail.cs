using Archery.Domain.Model.Common;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Archery.Data.EF.Entities;

[PrimaryKey(nameof(Id))]
public class ArcheryTrail : IAmIdentifiableById
{
    #region Public Properties

    public int AnimalCount { get; set; }

    public ICollection<Event>? Events { get; set; }

    public int Id { get; set; }

    [MaxLength(45)]
    public required string Location { get; set; }

    [MaxLength(45)]
    public required string Name { get; set; }

    [MaxLength(5)]
    public required string PostalCode { get; set; }

    #endregion
}