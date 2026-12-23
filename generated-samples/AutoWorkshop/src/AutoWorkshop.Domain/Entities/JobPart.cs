using AutoWorkshop.Domain.Common;

namespace AutoWorkshop.Domain.Entities;

public sealed class JobPart : IEntity, IAudit, ICorrelation
{
    public Guid Id { get; set; }

    public Guid ServiceJobId { get; set; }

    public Guid PartId { get; set; }

    public int Quantity { get; set; }

    public long UnitPriceCents { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? CorrelationId { get; set; }
}
