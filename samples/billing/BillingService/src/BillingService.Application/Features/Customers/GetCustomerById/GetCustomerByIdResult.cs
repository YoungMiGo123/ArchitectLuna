namespace BillingService.Application.Features.Customers.GetCustomerById;

public sealed record GetCustomerByIdResult(Guid Id, string Name, string Email);
