
using EventsApi.Application.Features.Events.UpdateSession.Contracts;


namespace EventsApi.Application.Features.Events.UpdateSession;

public static class UpdateSessionMappings
{

    public static UpdateSessionCommand ToCommand(this UpdateSessionRequest request, Guid id) =>
        new(id, request.EventId, request.Title);



    public static UpdateSessionResponse ToResponse(this UpdateSessionResult result) =>
        new(result.Id);

}
