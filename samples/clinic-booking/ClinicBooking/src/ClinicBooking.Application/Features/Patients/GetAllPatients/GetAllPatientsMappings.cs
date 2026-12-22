
using ClinicBooking.Application.Features.Patients.GetAllPatients.Contracts;


namespace ClinicBooking.Application.Features.Patients.GetAllPatients;

public static class GetAllPatientsMappings
{


    public static GetAllPatientsResponse ToResponse(this GetAllPatientsResult result) =>
        new(result.Id, result.FirstName, result.LastName, result.DateOfBirth, result.Email, result.PhoneNumber, result.MedicalAidNumber);

}
