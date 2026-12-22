using ClinicBooking.Application.Common.Results;
using Mediator;


namespace ClinicBooking.Application.Features.Appointments.RescheduleAppointment;

public sealed class RescheduleAppointmentHandler : IRequestHandler<RescheduleAppointmentCommand, Result<RescheduleAppointmentResult>>
{

    public async ValueTask<Result<RescheduleAppointmentResult>> Handle(RescheduleAppointmentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
