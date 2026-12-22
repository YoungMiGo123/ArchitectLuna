using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Persistence;
using ApprovalsService.Domain.Entities;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.GetApprovalRequestById;

public sealed class GetApprovalRequestByIdHandler : IRequestHandler<GetApprovalRequestByIdQuery, Result<GetApprovalRequestByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetApprovalRequestByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetApprovalRequestByIdResult>> Handle(GetApprovalRequestByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<ApprovalRequest>(message.Id);
        if (entity is null)
        {
            return Result<GetApprovalRequestByIdResult>.Failure(Error.NotFound($"ApprovalRequest '{message.Id}' was not found."));
        }

        return Result<GetApprovalRequestByIdResult>.Success(new GetApprovalRequestByIdResult(entity.Id, entity.Title, entity.RequestedBy, entity.AmountCents, entity.Status));
        // </architect:region>
    }
}
