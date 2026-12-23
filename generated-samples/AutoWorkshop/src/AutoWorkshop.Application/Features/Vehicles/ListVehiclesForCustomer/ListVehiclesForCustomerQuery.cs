using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Vehicles.ListVehiclesForCustomer;

public sealed record ListVehiclesForCustomerQuery(Guid CustomerId) : IRequest<Result<IReadOnlyList<ListVehiclesForCustomerResult>>>;
