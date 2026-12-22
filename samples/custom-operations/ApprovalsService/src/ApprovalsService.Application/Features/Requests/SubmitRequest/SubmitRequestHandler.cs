using ApprovalsService.Application.Common.Results;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.SubmitRequest;

public sealed class SubmitRequestHandler : IRequestHandler<SubmitRequestCommand, Result<SubmitRequestResult>>
{

    public async ValueTask<Result<SubmitRequestResult>> Handle(SubmitRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
