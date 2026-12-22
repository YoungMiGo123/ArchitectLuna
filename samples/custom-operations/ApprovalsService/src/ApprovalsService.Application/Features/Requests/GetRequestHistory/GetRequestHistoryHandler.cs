using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.GetRequestHistory;

public sealed class GetRequestHistoryHandler : IRequestHandler<GetRequestHistoryQuery, Result<GetRequestHistoryResult>>
{

    public async ValueTask<Result<GetRequestHistoryResult>> Handle(GetRequestHistoryQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
