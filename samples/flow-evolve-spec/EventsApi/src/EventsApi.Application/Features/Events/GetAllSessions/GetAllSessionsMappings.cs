
using EventsApi.Application.Features.Events.GetAllSessions.Contracts;


namespace EventsApi.Application.Features.Events.GetAllSessions;

public static class GetAllSessionsMappings
{


    public static GetAllSessionsResponse ToResponse(this GetAllSessionsResult result) =>
        new(result.Id, result.EventId, result.Title);

}
