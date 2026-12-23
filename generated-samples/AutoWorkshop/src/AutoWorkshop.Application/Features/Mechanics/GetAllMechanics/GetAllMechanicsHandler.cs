using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllMechanics;

public sealed class GetAllMechanicsHandler : IRequestHandler<GetAllMechanicsQuery, Result<PagedResult<GetAllMechanicsResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllMechanicsHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllMechanicsResult>>> Handle(GetAllMechanicsQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Mechanics.LongCountAsync(cancellationToken);
        var entities = await dbContext.Mechanics.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllMechanicsResult(entity.Id, entity.FullName, entity.HourlyRateCents)).ToList();
        return Result<PagedResult<GetAllMechanicsResult>>.Success(new PagedResult<GetAllMechanicsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
