using Mediator;

using SupportDesk.Common.Results;


namespace SupportDesk.Features.Tickets.ListOpenTickets;

public sealed class ListOpenTicketsHandler : IRequestHandler<ListOpenTicketsQuery, Result<ListOpenTicketsResult>>
{

    public async ValueTask<Result<ListOpenTicketsResult>> Handle(ListOpenTicketsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
