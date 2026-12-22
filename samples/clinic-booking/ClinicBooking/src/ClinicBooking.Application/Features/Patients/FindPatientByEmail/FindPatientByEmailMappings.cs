
using ClinicBooking.Application.Features.Patients.FindPatientByEmail.Contracts;


namespace ClinicBooking.Application.Features.Patients.FindPatientByEmail;

public static class FindPatientByEmailMappings
{


    public static FindPatientByEmailResponse ToResponse(this FindPatientByEmailResult result) =>
        new(result.Email);

}
