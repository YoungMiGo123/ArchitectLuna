using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.DeletePatient;

public sealed record DeletePatientCommand(Guid Id) : IRequest<Result<DeletePatientResult>>;
