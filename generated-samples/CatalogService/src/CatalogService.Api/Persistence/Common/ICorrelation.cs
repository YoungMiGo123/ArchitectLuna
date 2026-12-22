namespace CatalogService.Persistence.Common;

/// <summary>
/// The correlation id of the request that last wrote the row, so a row can be traced back to
/// that request's logs. Filled in on save.
/// </summary>
public interface ICorrelation
{
    string? CorrelationId { get; set; }
}
