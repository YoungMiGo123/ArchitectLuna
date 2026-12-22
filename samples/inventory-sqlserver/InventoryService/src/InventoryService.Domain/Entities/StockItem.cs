using InventoryService.Domain.Common;

namespace InventoryService.Domain.Entities;

public sealed class StockItem : BaseEntity
{
    public Guid WarehouseId { get; set; }

    public string Sku { get; set; } = string.Empty;

    public int QuantityOnHand { get; set; }

    public int ReorderLevel { get; set; }
}
