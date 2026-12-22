using ShopApi.Persistence.Common;

namespace ShopApi.Persistence.Entities;

public sealed class Order : BaseEntity
{
    public Guid CustomerId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset PlacedAt { get; set; }

    public long TotalCents { get; set; }

    public string Currency { get; set; } = string.Empty;
}
