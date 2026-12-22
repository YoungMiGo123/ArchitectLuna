using ClinicBooking.Application.Common.Results;
using Mediator;


namespace ClinicBooking.Application.Features.Appointments.CancelAppointment;

public sealed class CancelAppointmentHandler : IRequestHandler<CancelAppointmentCommand, Result<CancelAppointmentResult>>
{

    public async ValueTask<Result<CancelAppointmentResult>> Handle(CancelAppointmentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
