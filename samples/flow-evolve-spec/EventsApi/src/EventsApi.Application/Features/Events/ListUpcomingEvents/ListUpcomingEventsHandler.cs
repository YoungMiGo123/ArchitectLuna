using EventsApi.Application.Common.Results;
using Mediator;


namespace EventsApi.Application.Features.Events.ListUpcomingEvents;

public sealed class ListUpcomingEventsHandler : IRequestHandler<ListUpcomingEventsQuery, Result<ListUpcomingEventsResult>>
{

    public async ValueTask<Result<ListUpcomingEventsResult>> Handle(ListUpcomingEventsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
