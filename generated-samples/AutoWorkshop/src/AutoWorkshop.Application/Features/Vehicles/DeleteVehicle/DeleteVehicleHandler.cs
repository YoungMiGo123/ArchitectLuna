using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Vehicles.DeleteVehicle;

public sealed class DeleteVehicleHandler : IRequestHandler<DeleteVehicleCommand, Result<DeleteVehicleResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public DeleteVehicleHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<DeleteVehicleResult>> Handle(DeleteVehicleCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Vehicles.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteVehicleResult>.Failure(Error.NotFound($"Vehicle '{message.Id}' was not found."));
        }

        if (await dbContext.ServiceJobs.AnyAsync(x => x.VehicleId == message.Id, cancellationToken))
        {
            return Result<DeleteVehicleResult>.Failure(Error.Conflict($"Vehicle '{message.Id}' is still used by ServiceJob."));
        }

        dbContext.Vehicles.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<DeleteVehicleResult>.Success(new DeleteVehicleResult(message.Id));
        // </architect:region>
    }
}
