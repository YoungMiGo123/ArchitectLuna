using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Vehicles.CreateVehicle;

public sealed class CreateVehicleHandler : IRequestHandler<CreateVehicleCommand, Result<CreateVehicleResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public CreateVehicleHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<CreateVehicleResult>> Handle(CreateVehicleCommand message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        if (!await dbContext.Customers.AnyAsync(x => x.Id == message.CustomerId, cancellationToken))
        {
            return Result<CreateVehicleResult>.Failure(Error.Validation($"Customer '{message.CustomerId}' was not found."));
        }

        if (await dbContext.Vehicles.AnyAsync(x => x.Registration == message.Registration, cancellationToken))
        {
            return Result<CreateVehicleResult>.Failure(Error.Conflict("Another Vehicle already has this Registration."));
        }

        var entity = new Vehicle
        {
            Id = Guid.NewGuid(),
            CustomerId = message.CustomerId,
            Registration = message.Registration,
            Make = message.Make,
            Year = message.Year,
            Mileage = message.Mileage,
            Colour = message.Colour,
            Vin = message.Vin,
        };
        dbContext.Vehicles.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result<CreateVehicleResult>.Success(new CreateVehicleResult(entity.Id));
        // </architect:region>
    }
}
