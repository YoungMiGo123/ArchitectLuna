using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Parts.GetAllParts;

public sealed class GetAllPartsHandler : IRequestHandler<GetAllPartsQuery, Result<PagedResult<GetAllPartsResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllPartsHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllPartsResult>>> Handle(GetAllPartsQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Parts.LongCountAsync(cancellationToken);
        var entities = await dbContext.Parts.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllPartsResult(entity.Id, entity.Sku, entity.Name, entity.PriceCents, entity.StockQuantity)).ToList();
        return Result<PagedResult<GetAllPartsResult>>.Success(new PagedResult<GetAllPartsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
