
using ClinicBooking.Application.Features.Practitioners.GetPractitionerById.Contracts;


namespace ClinicBooking.Application.Features.Practitioners.GetPractitionerById;

public static class GetPractitionerByIdMappings
{


    public static GetPractitionerByIdResponse ToResponse(this GetPractitionerByIdResult result) =>
        new(result.Id, result.FullName, result.Specialty, result.ConsultationMinutes, result.AcceptingNewPatients);

}
