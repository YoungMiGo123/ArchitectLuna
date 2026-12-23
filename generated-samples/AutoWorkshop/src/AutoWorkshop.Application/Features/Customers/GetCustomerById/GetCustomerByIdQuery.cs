using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<Result<GetCustomerByIdResult>>;
