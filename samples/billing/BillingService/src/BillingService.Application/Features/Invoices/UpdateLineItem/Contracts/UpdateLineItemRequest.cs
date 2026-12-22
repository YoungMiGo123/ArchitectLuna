namespace BillingService.Application.Features.Invoices.UpdateLineItem.Contracts;

public sealed record UpdateLineItemRequest(Guid InvoiceId, string Description, int Quantity);
