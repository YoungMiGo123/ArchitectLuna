using Mediator;

using SupportDesk.Common.Results;


namespace SupportDesk.Features.Tickets.AssignTicket;

public sealed class AssignTicketHandler : IRequestHandler<AssignTicketCommand, Result<AssignTicketResult>>
{

    public async ValueTask<Result<AssignTicketResult>> Handle(AssignTicketCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
