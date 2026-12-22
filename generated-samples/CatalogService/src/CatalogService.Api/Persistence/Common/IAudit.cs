namespace CatalogService.Persistence.Common;

/// <summary>Who created and last changed a row, and when. Filled in on save; don't set these by hand.</summary>
public interface IAudit
{
    DateTime CreatedAt { get; set; }

    string? CreatedBy { get; set; }

    DateTime? UpdatedAt { get; set; }

    string? UpdatedBy { get; set; }
}
