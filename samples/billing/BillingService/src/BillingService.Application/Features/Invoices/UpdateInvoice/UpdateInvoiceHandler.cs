using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.UpdateInvoice;

public sealed class UpdateInvoiceHandler : IRequestHandler<UpdateInvoiceCommand, Result<UpdateInvoiceResult>>
{

    private readonly IInMemoryStore store;

    public UpdateInvoiceHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateInvoiceResult>> Handle(UpdateInvoiceCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Invoice>(message.Id);
        if (entity is null)
        {
            return Result<UpdateInvoiceResult>.Failure(Error.NotFound($"Invoice '{message.Id}' was not found."));
        }

        entity.CustomerId = message.CustomerId;
        entity.AmountCents = message.AmountCents;
        entity.Currency = message.Currency;
        store.Save(entity.Id, entity);
        return Result<UpdateInvoiceResult>.Success(new UpdateInvoiceResult(entity.Id));
        // </architect:region>
    }
}
