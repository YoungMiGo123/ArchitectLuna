using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateJobPart;

public sealed class UpdateJobPartHandler : IRequestHandler<UpdateJobPartCommand, Result<UpdateJobPartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateJobPartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateJobPartResult>> Handle(UpdateJobPartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.JobParts.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateJobPartResult>.Failure(Error.NotFound($"JobPart '{message.Id}' was not found."));
        }

        if (!await dbContext.ServiceJobs.AnyAsync(x => x.Id == message.ServiceJobId, cancellationToken))
        {
            return Result<UpdateJobPartResult>.Failure(Error.Validation($"ServiceJob '{message.ServiceJobId}' was not found."));
        }

        if (!await dbContext.Parts.AnyAsync(x => x.Id == message.PartId, cancellationToken))
        {
            return Result<UpdateJobPartResult>.Failure(Error.Validation($"Part '{message.PartId}' was not found."));
        }

        entity.ServiceJobId = message.ServiceJobId;
        entity.PartId = message.PartId;
        entity.Quantity = message.Quantity;
        entity.UnitPriceCents = message.UnitPriceCents;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateJobPartResult>.Success(new UpdateJobPartResult(entity.Id));
        // </architect:region>
    }
}
