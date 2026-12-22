namespace ClinicBooking.Application.Features.Practitioners.GetAllPractitioners;

public sealed record GetAllPractitionersResult(Guid Id, string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
