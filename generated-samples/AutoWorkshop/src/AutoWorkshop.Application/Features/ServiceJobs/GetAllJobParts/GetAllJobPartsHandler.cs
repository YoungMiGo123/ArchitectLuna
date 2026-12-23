using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllJobParts;

public sealed class GetAllJobPartsHandler : IRequestHandler<GetAllJobPartsQuery, Result<PagedResult<GetAllJobPartsResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllJobPartsHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllJobPartsResult>>> Handle(GetAllJobPartsQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.JobParts.LongCountAsync(cancellationToken);
        var entities = await dbContext.JobParts.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllJobPartsResult(entity.Id, entity.ServiceJobId, entity.PartId, entity.Quantity, entity.UnitPriceCents)).ToList();
        return Result<PagedResult<GetAllJobPartsResult>>.Success(new PagedResult<GetAllJobPartsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
