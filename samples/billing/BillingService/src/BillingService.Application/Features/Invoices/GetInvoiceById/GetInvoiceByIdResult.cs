namespace BillingService.Application.Features.Invoices.GetInvoiceById;

public sealed record GetInvoiceByIdResult(Guid Id, Guid CustomerId, long AmountCents, string Currency);
