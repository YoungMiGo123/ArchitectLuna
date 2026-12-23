using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Parts.DeletePart;

public sealed class DeletePartHandler : IRequestHandler<DeletePartCommand, Result<DeletePartResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeletePartHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeletePartResult>> Handle(DeletePartCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Parts.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeletePartResult>.Failure(Error.NotFound($"Part '{message.Id}' was not found."));
        }

        if (await dbContext.JobParts.AnyAsync(x => x.PartId == message.Id, cancellationToken))
        {
            return Result<DeletePartResult>.Failure(Error.Conflict($"Part '{message.Id}' is still used by JobPart."));
        }

        dbContext.Parts.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeletePartResult>.Success(new DeletePartResult(message.Id));
        // </architect:region>
    }
}
