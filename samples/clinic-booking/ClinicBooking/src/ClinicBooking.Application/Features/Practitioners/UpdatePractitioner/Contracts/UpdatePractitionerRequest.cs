namespace ClinicBooking.Application.Features.Practitioners.UpdatePractitioner.Contracts;

public sealed record UpdatePractitionerRequest(string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
