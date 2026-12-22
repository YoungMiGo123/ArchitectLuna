using ApprovalsService.Domain.Common;

namespace ApprovalsService.Domain.Entities;

public sealed class ApprovalRequest : BaseEntity
{
    public string Title { get; set; } = string.Empty;

    public Guid RequestedBy { get; set; }

    public long AmountCents { get; set; }

    public string Status { get; set; } = string.Empty;
}
