
using ClinicBooking.Application.Features.Practitioners.GetAllPractitioners.Contracts;


namespace ClinicBooking.Application.Features.Practitioners.GetAllPractitioners;

public static class GetAllPractitionersMappings
{


    public static GetAllPractitionersResponse ToResponse(this GetAllPractitionersResult result) =>
        new(result.Id, result.FullName, result.Specialty, result.ConsultationMinutes, result.AcceptingNewPatients);

}
