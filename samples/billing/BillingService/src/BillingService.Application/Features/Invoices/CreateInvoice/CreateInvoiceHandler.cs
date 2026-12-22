using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.CreateInvoice;

public sealed class CreateInvoiceHandler : IRequestHandler<CreateInvoiceCommand, Result<CreateInvoiceResult>>
{

    private readonly IInMemoryStore store;

    public CreateInvoiceHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateInvoiceResult>> Handle(CreateInvoiceCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Invoice
        {
            Id = Guid.NewGuid(),
            CustomerId = message.CustomerId,
            AmountCents = message.AmountCents,
            Currency = message.Currency,
        };
        store.Save(entity.Id, entity);
        return Result<CreateInvoiceResult>.Success(new CreateInvoiceResult(entity.Id));
        // </architect:region>
    }
}
