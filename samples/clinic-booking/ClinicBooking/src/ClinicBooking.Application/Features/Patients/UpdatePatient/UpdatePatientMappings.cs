
using ClinicBooking.Application.Features.Patients.UpdatePatient.Contracts;


namespace ClinicBooking.Application.Features.Patients.UpdatePatient;

public static class UpdatePatientMappings
{

    public static UpdatePatientCommand ToCommand(this UpdatePatientRequest request, Guid id) =>
        new(id, request.FirstName, request.LastName, request.DateOfBirth, request.Email, request.PhoneNumber, request.MedicalAidNumber);



    public static UpdatePatientResponse ToResponse(this UpdatePatientResult result) =>
        new(result.Id);

}
