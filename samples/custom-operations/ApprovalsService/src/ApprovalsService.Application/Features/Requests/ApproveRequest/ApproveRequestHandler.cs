using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.ApproveRequest;

public sealed class ApproveRequestHandler : IRequestHandler<ApproveRequestCommand, Result<ApproveRequestResult>>
{

    public async ValueTask<Result<ApproveRequestResult>> Handle(ApproveRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
