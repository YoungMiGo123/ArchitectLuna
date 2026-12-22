using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Customers.DeleteCustomer;

public sealed record DeleteCustomerCommand(Guid Id) : IRequest<Result<DeleteCustomerResult>>;
