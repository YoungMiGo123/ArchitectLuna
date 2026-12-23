using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Vehicles.GetAllVehicles;

public sealed record GetAllVehiclesQuery(int Page = 1, int PageSize = 20, Guid? CustomerId = null) : IRequest<Result<PagedResult<GetAllVehiclesResult>>>;
