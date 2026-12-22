using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.DeleteInvoice;

public sealed class DeleteInvoiceHandler : IRequestHandler<DeleteInvoiceCommand, Result<DeleteInvoiceResult>>
{

    private readonly IInMemoryStore store;

    public DeleteInvoiceHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteInvoiceResult>> Handle(DeleteInvoiceCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Invoice>(message.Id);
        if (entity is null)
        {
            return Result<DeleteInvoiceResult>.Failure(Error.NotFound($"Invoice '{message.Id}' was not found."));
        }

        store.Remove<Invoice>(message.Id);
        return Result<DeleteInvoiceResult>.Success(new DeleteInvoiceResult(message.Id));
        // </architect:region>
    }
}
