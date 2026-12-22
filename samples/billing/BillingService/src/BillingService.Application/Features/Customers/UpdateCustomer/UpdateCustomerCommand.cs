using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Customers.UpdateCustomer;

public sealed record UpdateCustomerCommand(Guid Id, string Name, string Email) : IRequest<Result<UpdateCustomerResult>>;
