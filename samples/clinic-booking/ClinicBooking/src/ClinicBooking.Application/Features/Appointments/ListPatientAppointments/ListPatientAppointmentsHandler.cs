using ClinicBooking.Application.Common.Results;
using Mediator;


namespace ClinicBooking.Application.Features.Appointments.ListPatientAppointments;

public sealed class ListPatientAppointmentsHandler : IRequestHandler<ListPatientAppointmentsQuery, Result<ListPatientAppointmentsResult>>
{

    public async ValueTask<Result<ListPatientAppointmentsResult>> Handle(ListPatientAppointmentsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
