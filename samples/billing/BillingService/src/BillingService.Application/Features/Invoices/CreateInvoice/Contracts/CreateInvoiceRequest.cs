namespace BillingService.Application.Features.Invoices.CreateInvoice.Contracts;

public sealed record CreateInvoiceRequest(Guid CustomerId, long AmountCents, string Currency);
