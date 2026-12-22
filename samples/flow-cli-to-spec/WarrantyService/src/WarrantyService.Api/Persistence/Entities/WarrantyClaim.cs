using WarrantyService.Persistence.Common;

namespace WarrantyService.Persistence.Entities;

public sealed class WarrantyClaim : BaseEntity
{
    public string ProductSerial { get; set; } = string.Empty;

    public DateOnly PurchasedOn { get; set; }

    public string CustomerEmail { get; set; } = string.Empty;

    public string ReportedFault { get; set; } = string.Empty;
}
