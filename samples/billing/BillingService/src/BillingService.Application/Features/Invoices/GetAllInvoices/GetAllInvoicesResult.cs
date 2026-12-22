namespace BillingService.Application.Features.Invoices.GetAllInvoices;

public sealed record GetAllInvoicesResult(Guid Id, Guid CustomerId, long AmountCents, string Currency);
