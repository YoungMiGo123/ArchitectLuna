using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob;

public sealed record UpdateServiceJobCommand(Guid Id, Guid VehicleId, string Description, string? Notes, DateTimeOffset BookedFor, long LabourCents, Guid? MechanicId) : IRequest<Result<UpdateServiceJobResult>>;
