using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.GetAllLineItems;

public sealed class GetAllLineItemsHandler : IRequestHandler<GetAllLineItemsQuery, Result<PagedResult<GetAllLineItemsResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllLineItemsHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllLineItemsResult>>> Handle(GetAllLineItemsQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<LineItem>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllLineItemsResult(entity.Id, entity.InvoiceId, entity.Description, entity.Quantity)).ToList();
        return Result<PagedResult<GetAllLineItemsResult>>.Success(new PagedResult<GetAllLineItemsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
