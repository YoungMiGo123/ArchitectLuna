
using EventsApi.Application.Features.Events.GetSessionById.Contracts;


namespace EventsApi.Application.Features.Events.GetSessionById;

public static class GetSessionByIdMappings
{


    public static GetSessionByIdResponse ToResponse(this GetSessionByIdResult result) =>
        new(result.Id, result.EventId, result.Title);

}
