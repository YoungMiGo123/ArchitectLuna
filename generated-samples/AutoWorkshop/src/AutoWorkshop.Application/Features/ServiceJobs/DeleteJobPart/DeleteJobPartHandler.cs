using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;

namespace AutoWorkshop.Application.Features.ServiceJobs.DeleteJobPart;

public sealed class DeleteJobPartHandler : IRequestHandler<DeleteJobPartCommand, Result<DeleteJobPartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteJobPartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteJobPartResult>> Handle(DeleteJobPartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.JobParts.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteJobPartResult>.Failure(Error.NotFound($"JobPart '{message.Id}' was not found."));
        }

        dbContext.JobParts.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteJobPartResult>.Success(new DeleteJobPartResult(message.Id));
        // </architect:region>
    }
}
