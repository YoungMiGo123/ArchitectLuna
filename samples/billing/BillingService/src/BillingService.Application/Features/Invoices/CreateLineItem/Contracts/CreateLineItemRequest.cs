namespace BillingService.Application.Features.Invoices.CreateLineItem.Contracts;

public sealed record CreateLineItemRequest(Guid InvoiceId, string Description, int Quantity);
