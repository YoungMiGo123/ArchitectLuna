
using SupportDesk.Features.Tickets.ResolveTicket.Contracts;


namespace SupportDesk.Features.Tickets.ResolveTicket;

public static class ResolveTicketMappings
{

    public static ResolveTicketCommand ToCommand(this ResolveTicketRequest request, Guid id) =>
        new(id, request.Resolution);



    public static ResolveTicketResponse ToResponse(this ResolveTicketResult result) =>
        new(result.Id);

}
