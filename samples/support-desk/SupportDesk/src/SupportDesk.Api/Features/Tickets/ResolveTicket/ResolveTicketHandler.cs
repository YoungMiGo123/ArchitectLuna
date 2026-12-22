using Mediator;

using SupportDesk.Common.Results;


namespace SupportDesk.Features.Tickets.ResolveTicket;

public sealed class ResolveTicketHandler : IRequestHandler<ResolveTicketCommand, Result<ResolveTicketResult>>
{

    public async ValueTask<Result<ResolveTicketResult>> Handle(ResolveTicketCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
