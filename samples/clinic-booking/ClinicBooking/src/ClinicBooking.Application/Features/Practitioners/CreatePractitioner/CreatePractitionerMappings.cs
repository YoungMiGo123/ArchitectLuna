
using ClinicBooking.Application.Features.Practitioners.CreatePractitioner.Contracts;


namespace ClinicBooking.Application.Features.Practitioners.CreatePractitioner;

public static class CreatePractitionerMappings
{

    public static CreatePractitionerCommand ToCommand(this CreatePractitionerRequest request) =>
        new(request.FullName, request.Specialty, request.ConsultationMinutes, request.AcceptingNewPatients);



    public static CreatePractitionerResponse ToResponse(this CreatePractitionerResult result) =>
        new(result.Id);

}
