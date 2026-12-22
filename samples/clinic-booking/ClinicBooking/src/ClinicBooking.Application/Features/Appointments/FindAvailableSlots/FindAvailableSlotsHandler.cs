using ClinicBooking.Application.Common.Results;
using Mediator;


namespace ClinicBooking.Application.Features.Appointments.FindAvailableSlots;

public sealed class FindAvailableSlotsHandler : IRequestHandler<FindAvailableSlotsQuery, Result<FindAvailableSlotsResult>>
{

    public async ValueTask<Result<FindAvailableSlotsResult>> Handle(FindAvailableSlotsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
