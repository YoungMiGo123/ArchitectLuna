
using ClinicBooking.Application.Features.Appointments.GetAppointmentById.Contracts;


namespace ClinicBooking.Application.Features.Appointments.GetAppointmentById;

public static class GetAppointmentByIdMappings
{


    public static GetAppointmentByIdResponse ToResponse(this GetAppointmentByIdResult result) =>
        new(result.Id, result.PatientId, result.PractitionerId, result.StartsAt, result.EndsAt, result.Status, result.Reason);

}
