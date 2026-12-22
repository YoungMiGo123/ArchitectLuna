using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.CreateLineItem;

public sealed class CreateLineItemHandler : IRequestHandler<CreateLineItemCommand, Result<CreateLineItemResult>>
{

    private readonly IInMemoryStore store;

    public CreateLineItemHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateLineItemResult>> Handle(CreateLineItemCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new LineItem
        {
            Id = Guid.NewGuid(),
            InvoiceId = message.InvoiceId,
            Description = message.Description,
            Quantity = message.Quantity,
        };
        store.Save(entity.Id, entity);
        return Result<CreateLineItemResult>.Success(new CreateLineItemResult(entity.Id));
        // </architect:region>
    }
}
