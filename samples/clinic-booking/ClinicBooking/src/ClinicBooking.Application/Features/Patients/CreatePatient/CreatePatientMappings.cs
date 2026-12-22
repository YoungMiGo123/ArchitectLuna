
using ClinicBooking.Application.Features.Patients.CreatePatient.Contracts;


namespace ClinicBooking.Application.Features.Patients.CreatePatient;

public static class CreatePatientMappings
{

    public static CreatePatientCommand ToCommand(this CreatePatientRequest request) =>
        new(request.FirstName, request.LastName, request.DateOfBirth, request.Email, request.PhoneNumber, request.MedicalAidNumber);



    public static CreatePatientResponse ToResponse(this CreatePatientResult result) =>
        new(result.Id);

}
