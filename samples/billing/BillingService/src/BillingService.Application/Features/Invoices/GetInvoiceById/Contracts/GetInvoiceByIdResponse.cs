namespace BillingService.Application.Features.Invoices.GetInvoiceById.Contracts;

public sealed record GetInvoiceByIdResponse(Guid Id, Guid CustomerId, long AmountCents, string Currency);
