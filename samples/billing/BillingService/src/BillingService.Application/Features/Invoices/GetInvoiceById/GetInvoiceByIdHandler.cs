using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.GetInvoiceById;

public sealed class GetInvoiceByIdHandler : IRequestHandler<GetInvoiceByIdQuery, Result<GetInvoiceByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetInvoiceByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetInvoiceByIdResult>> Handle(GetInvoiceByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Invoice>(message.Id);
        if (entity is null)
        {
            return Result<GetInvoiceByIdResult>.Failure(Error.NotFound($"Invoice '{message.Id}' was not found."));
        }

        return Result<GetInvoiceByIdResult>.Success(new GetInvoiceByIdResult(entity.Id, entity.CustomerId, entity.AmountCents, entity.Currency));
        // </architect:region>
    }
}
