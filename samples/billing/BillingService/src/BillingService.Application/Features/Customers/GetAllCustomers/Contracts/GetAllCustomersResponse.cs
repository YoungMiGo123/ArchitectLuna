namespace BillingService.Application.Features.Customers.GetAllCustomers.Contracts;

public sealed record GetAllCustomersResponse(Guid Id, string Name, string Email);
