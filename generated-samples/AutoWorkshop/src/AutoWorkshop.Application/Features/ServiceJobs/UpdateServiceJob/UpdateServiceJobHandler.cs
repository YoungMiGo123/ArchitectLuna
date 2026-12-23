using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.ServiceJobs.UpdateServiceJob;

public sealed class UpdateServiceJobHandler : IRequestHandler<UpdateServiceJobCommand, Result<UpdateServiceJobResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateServiceJobHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateServiceJobResult>> Handle(UpdateServiceJobCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.ServiceJobs.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateServiceJobResult>.Failure(Error.NotFound($"ServiceJob '{message.Id}' was not found."));
        }

        if (!await dbContext.Vehicles.AnyAsync(x => x.Id == message.VehicleId, cancellationToken))
        {
            return Result<UpdateServiceJobResult>.Failure(Error.Validation($"Vehicle '{message.VehicleId}' was not found."));
        }

        if (message.MechanicId is not null && !await dbContext.Technicians.AnyAsync(x => x.Id == message.MechanicId.Value, cancellationToken))
        {
            return Result<UpdateServiceJobResult>.Failure(Error.Validation($"Technician '{message.MechanicId}' was not found."));
        }

        entity.VehicleId = message.VehicleId;
        entity.Description = message.Description;
        entity.Notes = message.Notes;
        entity.BookedFor = message.BookedFor;
        entity.LabourCents = message.LabourCents;
        entity.MechanicId = message.MechanicId;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateServiceJobResult>.Success(new UpdateServiceJobResult(entity.Id));
        // </architect:region>
    }
}
