
using EventsApi.Application.Features.Events.GetEventById.Contracts;


namespace EventsApi.Application.Features.Events.GetEventById;

public static class GetEventByIdMappings
{


    public static GetEventByIdResponse ToResponse(this GetEventByIdResult result) =>
        new(result.Id, result.Title, result.StartsAt, result.Venue, result.Capacity);

}
