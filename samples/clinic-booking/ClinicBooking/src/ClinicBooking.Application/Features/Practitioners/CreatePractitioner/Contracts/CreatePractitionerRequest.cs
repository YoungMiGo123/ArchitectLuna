namespace ClinicBooking.Application.Features.Practitioners.CreatePractitioner.Contracts;

public sealed record CreatePractitionerRequest(string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
