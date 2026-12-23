using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.CreateJobPart;

public sealed class CreateJobPartHandler : IRequestHandler<CreateJobPartCommand, Result<CreateJobPartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateJobPartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateJobPartResult>> Handle(CreateJobPartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        if (!await dbContext.ServiceJobs.AnyAsync(x => x.Id == message.ServiceJobId, cancellationToken))
        {
            return Result<CreateJobPartResult>.Failure(Error.Validation($"ServiceJob '{message.ServiceJobId}' was not found."));
        }

        if (!await dbContext.Parts.AnyAsync(x => x.Id == message.PartId, cancellationToken))
        {
            return Result<CreateJobPartResult>.Failure(Error.Validation($"Part '{message.PartId}' was not found."));
        }

        var entity = new JobPart
        {
            Id = Guid.NewGuid(),
            ServiceJobId = message.ServiceJobId,
            PartId = message.PartId,
            Quantity = message.Quantity,
            UnitPriceCents = message.UnitPriceCents,
        };
        dbContext.JobParts.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateJobPartResult>.Success(new CreateJobPartResult(entity.Id));
        // </architect:region>
    }
}
