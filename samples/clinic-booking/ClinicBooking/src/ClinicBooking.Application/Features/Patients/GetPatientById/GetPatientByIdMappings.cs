
using ClinicBooking.Application.Features.Patients.GetPatientById.Contracts;


namespace ClinicBooking.Application.Features.Patients.GetPatientById;

public static class GetPatientByIdMappings
{


    public static GetPatientByIdResponse ToResponse(this GetPatientByIdResult result) =>
        new(result.Id, result.FirstName, result.LastName, result.DateOfBirth, result.Email, result.PhoneNumber, result.MedicalAidNumber);

}
