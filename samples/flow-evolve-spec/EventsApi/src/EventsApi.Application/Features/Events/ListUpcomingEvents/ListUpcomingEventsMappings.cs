
using EventsApi.Application.Features.Events.ListUpcomingEvents.Contracts;


namespace EventsApi.Application.Features.Events.ListUpcomingEvents;

public static class ListUpcomingEventsMappings
{


    public static ListUpcomingEventsResponse ToResponse(this ListUpcomingEventsResult result) =>
        new(result.From);

}
