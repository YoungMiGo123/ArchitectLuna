using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.GetAllServiceJobs;

public sealed class GetAllServiceJobsHandler : IRequestHandler<GetAllServiceJobsQuery, Result<PagedResult<GetAllServiceJobsResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllServiceJobsHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllServiceJobsResult>>> Handle(GetAllServiceJobsQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var query = dbContext.ServiceJobs.AsNoTracking();
        if (message.VehicleId is { } vehicleId)
        {
            query = query.Where(x => x.VehicleId == vehicleId);
        }

        if (message.MechanicId is { } mechanicId)
        {
            query = query.Where(x => x.MechanicId == mechanicId);
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var entities = await query.OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllServiceJobsResult(entity.Id, entity.VehicleId, entity.Description, entity.Notes, entity.BookedFor, entity.LabourCents, entity.Status, entity.CompletedAt, entity.MechanicId)).ToList();
        return Result<PagedResult<GetAllServiceJobsResult>>.Success(new PagedResult<GetAllServiceJobsResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
