using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.GetLineItemById;

public sealed class GetLineItemByIdHandler : IRequestHandler<GetLineItemByIdQuery, Result<GetLineItemByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetLineItemByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetLineItemByIdResult>> Handle(GetLineItemByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<LineItem>(message.Id);
        if (entity is null)
        {
            return Result<GetLineItemByIdResult>.Failure(Error.NotFound($"LineItem '{message.Id}' was not found."));
        }

        return Result<GetLineItemByIdResult>.Success(new GetLineItemByIdResult(entity.Id, entity.InvoiceId, entity.Description, entity.Quantity));
        // </architect:region>
    }
}
