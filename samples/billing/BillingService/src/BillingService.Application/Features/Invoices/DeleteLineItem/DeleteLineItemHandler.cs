using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.DeleteLineItem;

public sealed class DeleteLineItemHandler : IRequestHandler<DeleteLineItemCommand, Result<DeleteLineItemResult>>
{

    private readonly IInMemoryStore store;

    public DeleteLineItemHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteLineItemResult>> Handle(DeleteLineItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<LineItem>(message.Id);
        if (entity is null)
        {
            return Result<DeleteLineItemResult>.Failure(Error.NotFound($"LineItem '{message.Id}' was not found."));
        }

        store.Remove<LineItem>(message.Id);
        return Result<DeleteLineItemResult>.Success(new DeleteLineItemResult(message.Id));
        // </architect:region>
    }
}
