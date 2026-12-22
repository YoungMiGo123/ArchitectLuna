
using ClinicBooking.Application.Features.Appointments.UpdateAppointment.Contracts;


namespace ClinicBooking.Application.Features.Appointments.UpdateAppointment;

public static class UpdateAppointmentMappings
{

    public static UpdateAppointmentCommand ToCommand(this UpdateAppointmentRequest request, Guid id) =>
        new(id, request.PatientId, request.PractitionerId, request.StartsAt, request.EndsAt, request.Status, request.Reason);



    public static UpdateAppointmentResponse ToResponse(this UpdateAppointmentResult result) =>
        new(result.Id);

}
