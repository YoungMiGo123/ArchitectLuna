
using EventsApi.Application.Features.Events.CreateSession.Contracts;


namespace EventsApi.Application.Features.Events.CreateSession;

public static class CreateSessionMappings
{

    public static CreateSessionCommand ToCommand(this CreateSessionRequest request) =>
        new(request.EventId, request.Title);



    public static CreateSessionResponse ToResponse(this CreateSessionResult result) =>
        new(result.Id);

}
