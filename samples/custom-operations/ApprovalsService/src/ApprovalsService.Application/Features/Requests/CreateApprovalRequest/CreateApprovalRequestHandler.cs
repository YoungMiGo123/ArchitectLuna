using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Persistence;
using ApprovalsService.Domain.Entities;
using Mediator;


namespace ApprovalsService.Application.Features.Requests.CreateApprovalRequest;

public sealed class CreateApprovalRequestHandler : IRequestHandler<CreateApprovalRequestCommand, Result<CreateApprovalRequestResult>>
{

    private readonly IInMemoryStore store;

    public CreateApprovalRequestHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateApprovalRequestResult>> Handle(CreateApprovalRequestCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            Title = message.Title,
            RequestedBy = message.RequestedBy,
            AmountCents = message.AmountCents,
            Status = message.Status,
        };
        store.Save(entity.Id, entity);
        return Result<CreateApprovalRequestResult>.Success(new CreateApprovalRequestResult(entity.Id));
        // </architect:region>
    }
}
