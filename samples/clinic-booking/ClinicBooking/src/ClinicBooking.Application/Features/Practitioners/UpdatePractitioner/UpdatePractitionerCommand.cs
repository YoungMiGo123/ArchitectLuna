using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Practitioners.UpdatePractitioner;

public sealed record UpdatePractitionerCommand(Guid Id, string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients) : IRequest<Result<UpdatePractitionerResult>>;
