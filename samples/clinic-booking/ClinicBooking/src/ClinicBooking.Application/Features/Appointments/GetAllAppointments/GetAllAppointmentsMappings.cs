
using ClinicBooking.Application.Features.Appointments.GetAllAppointments.Contracts;


namespace ClinicBooking.Application.Features.Appointments.GetAllAppointments;

public static class GetAllAppointmentsMappings
{


    public static GetAllAppointmentsResponse ToResponse(this GetAllAppointmentsResult result) =>
        new(result.Id, result.PatientId, result.PractitionerId, result.StartsAt, result.EndsAt, result.Status, result.Reason);

}
