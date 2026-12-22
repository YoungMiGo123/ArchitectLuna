using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.UpdateLineItem;

public sealed class UpdateLineItemHandler : IRequestHandler<UpdateLineItemCommand, Result<UpdateLineItemResult>>
{

    private readonly IInMemoryStore store;

    public UpdateLineItemHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateLineItemResult>> Handle(UpdateLineItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<LineItem>(message.Id);
        if (entity is null)
        {
            return Result<UpdateLineItemResult>.Failure(Error.NotFound($"LineItem '{message.Id}' was not found."));
        }

        entity.InvoiceId = message.InvoiceId;
        entity.Description = message.Description;
        entity.Quantity = message.Quantity;
        store.Save(entity.Id, entity);
        return Result<UpdateLineItemResult>.Success(new UpdateLineItemResult(entity.Id));
        // </architect:region>
    }
}
