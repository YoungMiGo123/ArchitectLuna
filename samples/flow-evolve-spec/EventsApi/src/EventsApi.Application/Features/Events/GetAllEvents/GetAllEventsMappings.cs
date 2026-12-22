
using EventsApi.Application.Features.Events.GetAllEvents.Contracts;


namespace EventsApi.Application.Features.Events.GetAllEvents;

public static class GetAllEventsMappings
{


    public static GetAllEventsResponse ToResponse(this GetAllEventsResult result) =>
        new(result.Id, result.Title, result.StartsAt, result.Venue, result.Capacity);

}
