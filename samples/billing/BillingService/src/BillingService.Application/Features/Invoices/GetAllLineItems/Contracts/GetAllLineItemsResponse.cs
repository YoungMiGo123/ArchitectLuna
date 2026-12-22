namespace BillingService.Application.Features.Invoices.GetAllLineItems.Contracts;

public sealed record GetAllLineItemsResponse(Guid Id, Guid InvoiceId, string Description, int Quantity);
