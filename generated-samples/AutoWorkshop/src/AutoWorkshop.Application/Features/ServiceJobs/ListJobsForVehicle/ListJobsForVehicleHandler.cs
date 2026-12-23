// These usings are here for your code below. Need more? Put `global using ...;` in a file of your own.
#pragma warning disable IDE0005
using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using AutoWorkshop.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
#pragma warning restore IDE0005

namespace AutoWorkshop.Application.Features.ServiceJobs.ListJobsForVehicle;

public sealed class ListJobsForVehicleHandler : IRequestHandler<ListJobsForVehicleQuery, Result<IReadOnlyList<ListJobsForVehicleResult>>>
{
    // Add your own services here:
    // <architect:region name="services">
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public ListJobsForVehicleHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }
    // </architect:region>

    public async ValueTask<Result<IReadOnlyList<ListJobsForVehicleResult>>> Handle(ListJobsForVehicleQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var jobs = await dbContext.ServiceJobs.AsNoTracking()
            .Where(j => j.VehicleId == message.VehicleId)
            .OrderBy(j => j.BookedFor)
            .Select(ListJobsForVehicleResult.Projection)
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<ListJobsForVehicleResult>>.Success(jobs);
        // </architect:region>
    }
}
