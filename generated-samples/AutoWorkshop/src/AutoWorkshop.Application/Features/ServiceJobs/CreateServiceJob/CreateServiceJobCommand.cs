using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateServiceJob;

public sealed record CreateServiceJobCommand(Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, Guid? MechanicId) : IRequest<Result<CreateServiceJobResult>>;
