using AutoWorkshop.Application.Common.Results;
using AutoWorkshop.Application.Persistence;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace AutoWorkshop.Application.Features.Vehicles.GetAllVehicles;

public sealed class GetAllVehiclesHandler : IRequestHandler<GetAllVehiclesQuery, Result<PagedResult<GetAllVehiclesResult>>>
{
    private readonly IAutoWorkshopDbContextFactory _dbContextFactory;

    public GetAllVehiclesHandler(IAutoWorkshopDbContextFactory dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async ValueTask<Result<PagedResult<GetAllVehiclesResult>>> Handle(GetAllVehiclesQuery message, CancellationToken cancellationToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(cancellationToken);

        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var totalCount = await dbContext.Vehicles.LongCountAsync(cancellationToken);
        var entities = await dbContext.Vehicles.AsNoTracking().OrderBy(x => x.Id).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = entities.Select(entity => new GetAllVehiclesResult(entity.Id, entity.CustomerId, entity.Registration, entity.Make, entity.Year, entity.Mileage, entity.Colour, entity.Vin)).ToList();
        return Result<PagedResult<GetAllVehiclesResult>>.Success(new PagedResult<GetAllVehiclesResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
