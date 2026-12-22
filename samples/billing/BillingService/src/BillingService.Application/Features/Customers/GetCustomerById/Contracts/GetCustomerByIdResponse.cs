namespace BillingService.Application.Features.Customers.GetCustomerById.Contracts;

public sealed record GetCustomerByIdResponse(Guid Id, string Name, string Email);
