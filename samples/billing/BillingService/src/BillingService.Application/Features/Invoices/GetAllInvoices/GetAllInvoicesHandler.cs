using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Invoices.GetAllInvoices;

public sealed class GetAllInvoicesHandler : IRequestHandler<GetAllInvoicesQuery, Result<PagedResult<GetAllInvoicesResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllInvoicesHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllInvoicesResult>>> Handle(GetAllInvoicesQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Invoice>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllInvoicesResult(entity.Id, entity.CustomerId, entity.AmountCents, entity.Currency)).ToList();
        return Result<PagedResult<GetAllInvoicesResult>>.Success(new PagedResult<GetAllInvoicesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
