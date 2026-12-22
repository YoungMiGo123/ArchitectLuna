using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdQuery(Guid Id) : IRequest<Result<GetCustomerByIdResult>>;
