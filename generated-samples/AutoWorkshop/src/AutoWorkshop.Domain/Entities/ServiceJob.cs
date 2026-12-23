using AutoWorkshop.Domain.Common;

namespace AutoWorkshop.Domain.Entities;

public sealed class ServiceJob : IEntity, IAudit, ICorrelation
{
    public Guid Id { get; set; }

    public Guid VehicleId { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTimeOffset BookedFor { get; set; }

    public long LabourCents { get; set; }

    public global::AutoWorkshop.Domain.Enums.ServiceJobStatus Status { get; set; } = global::AutoWorkshop.Domain.Enums.ServiceJobStatus.Booked;

    public DateTimeOffset? CompletedAt { get; set; }

    public Guid? MechanicId { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? CorrelationId { get; set; }
}
