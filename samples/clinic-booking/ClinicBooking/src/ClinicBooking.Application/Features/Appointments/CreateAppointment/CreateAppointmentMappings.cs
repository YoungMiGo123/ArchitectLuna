
using ClinicBooking.Application.Features.Appointments.CreateAppointment.Contracts;


namespace ClinicBooking.Application.Features.Appointments.CreateAppointment;

public static class CreateAppointmentMappings
{

    public static CreateAppointmentCommand ToCommand(this CreateAppointmentRequest request) =>
        new(request.PatientId, request.PractitionerId, request.StartsAt, request.EndsAt, request.Status, request.Reason);



    public static CreateAppointmentResponse ToResponse(this CreateAppointmentResult result) =>
        new(result.Id);

}
