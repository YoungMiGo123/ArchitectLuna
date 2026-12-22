using BillingService.Domain.Common;

namespace BillingService.Domain.Entities;

public sealed class Invoice : BaseEntity
{
    public Guid CustomerId { get; set; }

    public long AmountCents { get; set; }

    public string Currency { get; set; } = string.Empty;
}
