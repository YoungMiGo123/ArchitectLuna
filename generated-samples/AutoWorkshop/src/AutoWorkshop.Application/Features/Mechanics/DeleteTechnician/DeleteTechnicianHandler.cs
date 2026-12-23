using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Mechanics.DeleteTechnician;

public sealed class DeleteTechnicianHandler : IRequestHandler<DeleteTechnicianCommand, Result<DeleteTechnicianResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteTechnicianHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteTechnicianResult>> Handle(DeleteTechnicianCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Technicians.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteTechnicianResult>.Failure(Error.NotFound($"Technician '{message.Id}' was not found."));
        }

        if (await dbContext.ServiceJobs.AnyAsync(x => x.MechanicId == message.Id, cancellationToken))
        {
            return Result<DeleteTechnicianResult>.Failure(Error.Conflict($"Technician '{message.Id}' is still used by ServiceJob."));
        }

        dbContext.Technicians.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteTechnicianResult>.Success(new DeleteTechnicianResult(message.Id));
        // </architect:region>
    }
}
