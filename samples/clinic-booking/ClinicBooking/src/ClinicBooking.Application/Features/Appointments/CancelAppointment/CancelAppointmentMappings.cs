
using ClinicBooking.Application.Features.Appointments.CancelAppointment.Contracts;


namespace ClinicBooking.Application.Features.Appointments.CancelAppointment;

public static class CancelAppointmentMappings
{

    public static CancelAppointmentCommand ToCommand(this CancelAppointmentRequest request, Guid id) =>
        new(id, request.CancellationReason);



    public static CancelAppointmentResponse ToResponse(this CancelAppointmentResult result) =>
        new(result.Id);

}
