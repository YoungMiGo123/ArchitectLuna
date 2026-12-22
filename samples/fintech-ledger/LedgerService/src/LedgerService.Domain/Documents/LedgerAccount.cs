using LedgerService.Domain.Common;

namespace LedgerService.Domain.Documents;

public sealed class LedgerAccount : BaseEntity
{
    public string AccountNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Currency { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public bool IsClosed { get; set; }
}
