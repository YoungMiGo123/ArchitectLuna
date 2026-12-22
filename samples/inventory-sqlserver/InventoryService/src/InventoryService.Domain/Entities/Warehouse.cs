using InventoryService.Domain.Common;

namespace InventoryService.Domain.Entities;

public sealed class Warehouse : BaseEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;
}
