namespace CatalogService.Persistence.Common;

/// <summary>Every stored entity: a Guid identity.</summary>
public interface IEntity
{
    Guid Id { get; set; }
}
