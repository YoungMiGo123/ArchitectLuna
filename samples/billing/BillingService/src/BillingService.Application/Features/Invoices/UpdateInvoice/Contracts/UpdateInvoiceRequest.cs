namespace BillingService.Application.Features.Invoices.UpdateInvoice.Contracts;

public sealed record UpdateInvoiceRequest(Guid CustomerId, long AmountCents, string Currency);
