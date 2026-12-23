using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Vehicles.UpdateVehicle;

public sealed class UpdateVehicleHandler : IRequestHandler<UpdateVehicleCommand, Result<UpdateVehicleResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public UpdateVehicleHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<UpdateVehicleResult>> Handle(UpdateVehicleCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Vehicles.FindAsync(new object[] { message.Id }, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateVehicleResult>.Failure(Error.NotFound($"Vehicle '{message.Id}' was not found."));
        }

        if (!await dbContext.Customers.AnyAsync(x => x.Id == message.CustomerId, cancellationToken))
        {
            return Result<UpdateVehicleResult>.Failure(Error.Validation($"Customer '{message.CustomerId}' was not found."));
        }

        if (await dbContext.Vehicles.AnyAsync(x => x.Id != message.Id && x.Registration == message.Registration, cancellationToken))
        {
            return Result<UpdateVehicleResult>.Failure(Error.Conflict("Another Vehicle already has this Registration."));
        }

        entity.CustomerId = message.CustomerId;
        entity.Registration = message.Registration;
        entity.Make = message.Make;
        entity.Year = message.Year;
        entity.Mileage = message.Mileage;
        entity.Colour = message.Colour;
        entity.Vin = message.Vin;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<UpdateVehicleResult>.Success(new UpdateVehicleResult(entity.Id));
        // </architect:region>
    }
}
