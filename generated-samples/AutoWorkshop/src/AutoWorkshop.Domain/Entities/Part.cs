using AutoWorkshop.Domain.Common;

namespace AutoWorkshop.Domain.Entities;

public sealed class Part : IEntity, IAudit, ICorrelation
{
    public Guid Id { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public long PriceCents { get; set; }

    public int StockQuantity { get; set; } = 0;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? CorrelationId { get; set; }
}
