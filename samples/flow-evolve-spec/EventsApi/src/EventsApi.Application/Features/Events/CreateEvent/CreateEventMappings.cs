
using EventsApi.Application.Features.Events.CreateEvent.Contracts;


namespace EventsApi.Application.Features.Events.CreateEvent;

public static class CreateEventMappings
{

    public static CreateEventCommand ToCommand(this CreateEventRequest request) =>
        new(request.Title, request.StartsAt, request.Venue, request.Capacity);



    public static CreateEventResponse ToResponse(this CreateEventResult result) =>
        new(result.Id);

}
