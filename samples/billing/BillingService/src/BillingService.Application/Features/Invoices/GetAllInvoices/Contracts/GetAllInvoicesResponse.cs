namespace BillingService.Application.Features.Invoices.GetAllInvoices.Contracts;

public sealed record GetAllInvoicesResponse(Guid Id, Guid CustomerId, long AmountCents, string Currency);
