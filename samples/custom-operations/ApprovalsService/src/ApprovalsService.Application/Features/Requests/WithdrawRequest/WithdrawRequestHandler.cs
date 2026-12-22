using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.WithdrawRequest;

public sealed class WithdrawRequestHandler : IRequestHandler<WithdrawRequestCommand, Result<WithdrawRequestResult>>
{

    public async ValueTask<Result<WithdrawRequestResult>> Handle(WithdrawRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
