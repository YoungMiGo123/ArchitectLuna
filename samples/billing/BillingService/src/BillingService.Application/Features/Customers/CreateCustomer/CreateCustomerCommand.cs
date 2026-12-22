using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Customers.CreateCustomer;

public sealed record CreateCustomerCommand(string Name, string Email) : IRequest<Result<CreateCustomerResult>>;
