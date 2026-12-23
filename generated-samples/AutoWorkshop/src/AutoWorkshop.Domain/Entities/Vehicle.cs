using AutoWorkshop.Domain.Common;

namespace AutoWorkshop.Domain.Entities;

public sealed class Vehicle : IEntity, IAudit, ICorrelation
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string Registration { get; set; } = string.Empty;

    public string Make { get; set; } = string.Empty;

    public short Year { get; set; }

    public int Mileage { get; set; }

    public string? Colour { get; set; }

    public string Vin { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public string? CorrelationId { get; set; }
}
