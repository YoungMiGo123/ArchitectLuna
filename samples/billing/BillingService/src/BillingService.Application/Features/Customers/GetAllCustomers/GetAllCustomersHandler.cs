using BillingService.Application.Common.Results;
using BillingService.Application.Persistence;
using BillingService.Domain.Entities;
using Mediator;


namespace BillingService.Application.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersHandler : IRequestHandler<GetAllCustomersQuery, Result<PagedResult<GetAllCustomersResult>>>
{

    private readonly IInMemoryStore store;

    public GetAllCustomersHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllCustomersResult>>> Handle(GetAllCustomersQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Customer>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllCustomersResult(entity.Id, entity.Name, entity.Email)).ToList();
        return Result<PagedResult<GetAllCustomersResult>>.Success(new PagedResult<GetAllCustomersResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
