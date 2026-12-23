using AutoWorkshop.Domain.Common;

namespace AutoWorkshop.Domain.Entities;

public sealed class Technician : IEntity, IAudit, ICorrelation
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public long HourlyRateCents { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? CorrelationId { get; set; }
}
