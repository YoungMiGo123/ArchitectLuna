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
        var query = dbContext.JobParts.AsNoTracking();
        if (message.ServiceJobId is { } serviceJobId)
        {
            query = query.Where(x => x.ServiceJobId == serviceJobId);
        }

        if (message.PartId is { } partId)
        {
            query = query.Where(x => x.PartId == partId);
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var entities = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllJobPartsResult(entity.Id, entity.ServiceJobId, entity.PartId, entity.Quantity, entity.UnitPriceCents)).ToList();
        return Result<PagedResult<GetAllJobPartsResult>>.Success(new PagedResult<GetAllJobPartsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
