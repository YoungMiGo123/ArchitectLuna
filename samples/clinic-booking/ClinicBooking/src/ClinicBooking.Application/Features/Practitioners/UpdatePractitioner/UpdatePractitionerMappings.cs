
using ClinicBooking.Application.Features.Practitioners.UpdatePractitioner.Contracts;


namespace ClinicBooking.Application.Features.Practitioners.UpdatePractitioner;

public static class UpdatePractitionerMappings
{

    public static UpdatePractitionerCommand ToCommand(this UpdatePractitionerRequest request, Guid id) =>
        new(id, request.FullName, request.Specialty, request.ConsultationMinutes, request.AcceptingNewPatients);



    public static UpdatePractitionerResponse ToResponse(this UpdatePractitionerResult result) =>
        new(result.Id);

}
