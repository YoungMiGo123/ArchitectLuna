using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.ListPendingRequests;

public sealed class ListPendingRequestsHandler : IRequestHandler<ListPendingRequestsQuery, Result<ListPendingRequestsResult>>
{

    public async ValueTask<Result<ListPendingRequestsResult>> Handle(ListPendingRequestsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
