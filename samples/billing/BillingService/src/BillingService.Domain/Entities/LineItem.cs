using BillingService.Domain.Common;

namespace BillingService.Domain.Entities;

public sealed class LineItem : BaseEntity
{
    public Guid InvoiceId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }
}
