using ShopApi.Persistence.Common;

namespace ShopApi.Persistence.Entities;

public sealed class OrderLine : BaseEntity
{
    public Guid OrderId { get; set; }

    public Guid ProductId { get; set; }

    public int Quantity { get; set; }

    public long UnitPriceCents { get; set; }
}
