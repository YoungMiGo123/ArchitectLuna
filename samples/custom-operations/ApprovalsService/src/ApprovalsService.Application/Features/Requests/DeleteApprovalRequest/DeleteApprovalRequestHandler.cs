using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Persistence;
using ApprovalsService.Domain.Entities;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.DeleteApprovalRequest;

public sealed class DeleteApprovalRequestHandler : IRequestHandler<DeleteApprovalRequestCommand, Result<DeleteApprovalRequestResult>>
{

    private readonly IInMemoryStore store;

    public DeleteApprovalRequestHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteApprovalRequestResult>> Handle(DeleteApprovalRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<ApprovalRequest>(message.Id);
        if (entity is null)
        {
            return Result<DeleteApprovalRequestResult>.Failure(Error.NotFound($"ApprovalRequest '{message.Id}' was not found."));
        }

        store.Remove<ApprovalRequest>(message.Id);
        return Result<DeleteApprovalRequestResult>.Success(new DeleteApprovalRequestResult(message.Id));
        // </architect:region>
    }
}
