using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.GetAllTechnicians;

public sealed class GetAllTechniciansHandler : IRequestHandler<GetAllTechniciansQuery, Result<PagedResult<GetAllTechniciansResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllTechniciansHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllTechniciansResult>>> Handle(GetAllTechniciansQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Technicians.LongCountAsync(cancellationToken);
        var entities = await dbContext.Technicians.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllTechniciansResult(entity.Id, entity.FullName, entity.HourlyRateCents)).ToList();
        return Result<PagedResult<GetAllTechniciansResult>>.Success(new PagedResult<GetAllTechniciansResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
