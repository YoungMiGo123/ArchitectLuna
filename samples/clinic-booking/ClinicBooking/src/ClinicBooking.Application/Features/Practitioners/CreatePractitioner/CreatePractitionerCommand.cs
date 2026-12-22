using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Practitioners.CreatePractitioner;

public sealed record CreatePractitionerCommand(string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients) : IRequest<Result<CreatePractitionerResult>>;
