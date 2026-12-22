namespace ClinicBooking.Application.Features.Practitioners.GetAllPractitioners.Contracts;

public sealed record GetAllPractitionersResponse(Guid Id, string FullName, string Specialty, int ConsultationMinutes, bool AcceptingNewPatients);
