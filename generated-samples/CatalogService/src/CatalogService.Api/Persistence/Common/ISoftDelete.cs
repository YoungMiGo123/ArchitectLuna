namespace CatalogService.Persistence.Common;

/// <summary>Deleting marks the row instead of removing it, and reads leave marked rows out.</summary>
public interface ISoftDelete
{
    bool IsDeleted { get; set; }
}
