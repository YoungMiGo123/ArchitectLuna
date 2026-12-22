namespace ClinicBooking.Application.Features.Practitioners.GetPractitionerById.Contracts;

public sealed record GetPractitionerByIdResponse(Guid Id, string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
