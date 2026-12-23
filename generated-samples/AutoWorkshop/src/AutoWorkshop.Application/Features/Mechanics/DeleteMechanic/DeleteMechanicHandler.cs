using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.DeleteMechanic;

public sealed class DeleteMechanicHandler : IRequestHandler<DeleteMechanicCommand, Result<DeleteMechanicResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteMechanicHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteMechanicResult>> Handle(DeleteMechanicCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Mechanics.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteMechanicResult>.Failure(Error.NotFound($"Mechanic '{message.Id}' was not found."));
        }

        if (await dbContext.ServiceJobs.AnyAsync(x => x.MechanicId == message.Id, cancellationToken))
        {
            return Result<DeleteMechanicResult>.Failure(Error.Conflict($"Mechanic '{message.Id}' is still used by ServiceJob."));
        }

        dbContext.Mechanics.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteMechanicResult>.Success(new DeleteMechanicResult(message.Id));
        // </architect:region>
    }
}
