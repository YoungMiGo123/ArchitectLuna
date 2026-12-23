using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.DeleteServiceJob;

public sealed class DeleteServiceJobHandler : IRequestHandler<DeleteServiceJobCommand, Result<DeleteServiceJobResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteServiceJobHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteServiceJobResult>> Handle(DeleteServiceJobCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.ServiceJobs.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteServiceJobResult>.Failure(Error.NotFound($"ServiceJob '{message.Id}' was not found."));
        }

        if (await dbContext.JobParts.AnyAsync(x => x.ServiceJobId == message.Id, cancellationToken))
        {
            return Result<DeleteServiceJobResult>.Failure(Error.Conflict($"ServiceJob '{message.Id}' is still used by JobPart."));
        }

        dbContext.ServiceJobs.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteServiceJobResult>.Success(new DeleteServiceJobResult(message.Id));
        // </architect:region>
    }
}
