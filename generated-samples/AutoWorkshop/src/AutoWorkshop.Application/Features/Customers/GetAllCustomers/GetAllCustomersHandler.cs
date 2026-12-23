using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Customers.GetAllCustomers;

public sealed class GetAllCustomersHandler : IRequestHandler<GetAllCustomersQuery, Result<PagedResult<GetAllCustomersResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllCustomersHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllCustomersResult>>> Handle(GetAllCustomersQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Customers.LongCountAsync(cancellationToken);
        var entities = await dbContext.Customers.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllCustomersResult(entity.Id, entity.FullName, entity.Email, entity.MobileNumber, entity.PreferredContact)).ToList();
        return Result<PagedResult<GetAllCustomersResult>>.Success(new PagedResult<GetAllCustomersResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
