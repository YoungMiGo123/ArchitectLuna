using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Vehicles.GetVehicleById;

public sealed class GetVehicleByIdHandler : IRequestHandler<GetVehicleByIdQuery, Result<GetVehicleByIdResult>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetVehicleByIdHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<GetVehicleByIdResult>> Handle(GetVehicleByIdQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var entity = await dbContext.Vehicles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetVehicleByIdResult>.Failure(Error.NotFound($"Vehicle '{message.Id}' was not found."));
        }

        return Result<GetVehicleByIdResult>.Success(new GetVehicleByIdResult(entity.Id, entity.CustomerId, entity.Registration, entity.Make, entity.Year, entity.Mileage, entity.Colour, entity.Vin));
        // </architect:region>
    }
}
