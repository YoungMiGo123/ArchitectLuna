
using ClinicBooking.Application.Features.Appointments.RescheduleAppointment.Contracts;


namespace ClinicBooking.Application.Features.Appointments.RescheduleAppointment;

public static class RescheduleAppointmentMappings
{

    public static RescheduleAppointmentCommand ToCommand(this RescheduleAppointmentRequest request, Guid id) =>
        new(id, request.NewStartsAt, request.NewEndsAt);



    public static RescheduleAppointmentResponse ToResponse(this RescheduleAppointmentResult result) =>
        new(result.Id);

}
