namespace ClinicBooking.Application.Features.Practitioners.GetPractitionerById;

public sealed record GetPractitionerByIdResult(Guid Id, string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
