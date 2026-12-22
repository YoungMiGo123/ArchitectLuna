using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Persistence;
using ApprovalsService.Domain.Entities;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.UpdateApprovalRequest;

public sealed class UpdateApprovalRequestHandler : IRequestHandler<UpdateApprovalRequestCommand, Result<UpdateApprovalRequestResult>>
{

    private readonly IInMemoryStore store;

    public UpdateApprovalRequestHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateApprovalRequestResult>> Handle(UpdateApprovalRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<ApprovalRequest>(message.Id);
        if (entity is null)
        {
            return Result<UpdateApprovalRequestResult>.Failure(Error.NotFound($"ApprovalRequest '{message.Id}' was not found."));
        }

        entity.Title = message.Title;
        entity.RequestedBy = message.RequestedBy;
        entity.AmountCents = message.AmountCents;
        entity.Status = message.Status;
        store.Save(entity.Id, entity);
        return Result<UpdateApprovalRequestResult>.Success(new UpdateApprovalRequestResult(entity.Id));
        // </architect:region>
    }
}
