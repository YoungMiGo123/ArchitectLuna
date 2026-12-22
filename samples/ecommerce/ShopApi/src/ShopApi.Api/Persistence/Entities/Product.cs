using ShopApi.Persistence.Common;

namespace ShopApi.Persistence.Entities;

public sealed class Product : BaseEntity
{
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public long PriceCents { get; set; }

    public string Currency { get; set; } = string.Empty;

    public bool IsPublished { get; set; }
}
