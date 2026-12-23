// These usings are here for your code below. Need more? Put `global using ...;` in a file of your own.
#pragma warning disable IDE0005
using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using AutoWorkshop.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
#pragma warning restore IDE0005

namespace AutoWorkshop.Application.Features.ServiceJobs.GetJobCost;

public sealed class GetJobCostHandler : IRequestHandler<GetJobCostQuery, Result<GetJobCostResult>>
{
    // Add your own services here:
    // <architect:region name="services">
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetJobCostHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }
    // </architect:region>

    public async ValueTask<Result<GetJobCostResult>> Handle(GetJobCostQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var labour = await dbContext.ServiceJobs.AsNoTracking()
            .Where(j => j.Id == message.Id)
            .Select(j => (long?)j.LabourCents)
            .FirstOrDefaultAsync(cancellationToken);
        if (labour is null)
        {
            return Result<GetJobCostResult>.Failure(Error.NotFound($"ServiceJob '{message.Id}' was not found."));
        }

        var parts = await dbContext.JobParts.AsNoTracking()
            .Where(p => p.ServiceJobId == message.Id)
            .SumAsync(p => p.Quantity * p.UnitPriceCents, cancellationToken);
        return Result<GetJobCostResult>.Success(new GetJobCostResult(labour.Value, parts, labour.Value + parts));
        // </architect:region>
    }
}
