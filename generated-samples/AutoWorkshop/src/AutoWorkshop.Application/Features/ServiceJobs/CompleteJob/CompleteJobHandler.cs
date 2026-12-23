// These usings are here for your code below. Need more? Put `global using ...;` in a file of your own.
#pragma warning disable IDE0005
using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using AutoWorkshop.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
#pragma warning restore IDE0005

namespace AutoWorkshop.Application.Features.ServiceJobs.CompleteJob;

public sealed class CompleteJobHandler : IRequestHandler<CompleteJobCommand, Result<CompleteJobResult>>
{
    // Add your own services here:
    // <architect:region name="services">
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CompleteJobHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }
    // </architect:region>

    public async ValueTask<Result<CompleteJobResult>> Handle(CompleteJobCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        var job = await dbContext.ServiceJobs.FirstOrDefaultAsync(j => j.Id == message.Id, cancellationToken);
        if (job is null)
        {
            return Result<CompleteJobResult>.Failure(Error.NotFound($"ServiceJob '{message.Id}' was not found."));
        }

        if (job.Status != ServiceJobStatus.InProgress)
        {
            return Result<CompleteJobResult>.Failure(Error.Conflict($"ServiceJob '{message.Id}' is {job.Status}, not InProgress."));
        }

        job.Status = ServiceJobStatus.Completed;
        job.CompletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        // From is generated and follows ServiceJob's fields.
        return Result<CompleteJobResult>.Success(CompleteJobResult.From(job));
        // </architect:region>
    }
}
