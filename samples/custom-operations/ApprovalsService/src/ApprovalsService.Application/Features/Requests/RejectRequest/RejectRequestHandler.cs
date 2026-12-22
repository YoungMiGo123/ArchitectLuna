using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.RejectRequest;

public sealed class RejectRequestHandler : IRequestHandler<RejectRequestCommand, Result<RejectRequestResult>>
{

    public async ValueTask<Result<RejectRequestResult>> Handle(RejectRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
