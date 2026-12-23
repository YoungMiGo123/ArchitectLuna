// These usings are here for your code below. Need more? Put `global using ...;` in a file of your own.
#pragma warning disable IDE0005
using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using AutoWorkshop.Domain.Entities;
using AutoWorkshop.Domain.Enums;
using Mediator;
using Microsoft.EntityFrameworkCore;
#pragma warning restore IDE0005

namespace AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer;

public sealed class ListVehiclesForCustomerHandler : IRequestHandler<ListVehiclesForCustomerQuery, Result<IReadOnlyList<ListVehiclesForCustomerResult>>>
{
    // Add your own services here:
    // <architect:region name="services">
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public ListVehiclesForCustomerHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }
    // </architect:region>

    public async ValueTask<Result<IReadOnlyList<ListVehiclesForCustomerResult>>> Handle(ListVehiclesForCustomerQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // Projection is generated and follows Vehicle's fields, so this keeps compiling when they change.
        var vehicles = await dbContext.Vehicles.AsNoTracking()
            .Where(v => v.CustomerId == message.CustomerId)
            .OrderBy(v => v.Registration)
            .Select(ListVehiclesForCustomerResult.Projection)
            .ToListAsync(cancellationToken);
        return Result<IReadOnlyList<ListVehiclesForCustomerResult>>.Success(vehicles);
        // </architect:region>
    }
}
