
using EventsApi.Application.Features.Events.UpdateEvent.Contracts;


namespace EventsApi.Application.Features.Events.UpdateEvent;

public static class UpdateEventMappings
{

    public static UpdateEventCommand ToCommand(this UpdateEventRequest request, Guid id) =>
        new(id, request.Title, request.StartsAt, request.Venue, request.Capacity);



    public static UpdateEventResponse ToResponse(this UpdateEventResult result) =>
        new(result.Id);

}
