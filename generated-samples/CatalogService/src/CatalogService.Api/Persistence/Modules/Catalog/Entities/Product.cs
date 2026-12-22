using CatalogService.Persistence.Common;

namespace CatalogService.Persistence.Modules.Catalog.Entities;

public sealed class Product : BaseEntity
{
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long PriceCents { get; set; }
}
