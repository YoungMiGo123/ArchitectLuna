namespace BillingService.Application.Features.Invoices.GetAllLineItems;

public sealed record GetAllLineItemsResult(Guid Id, Guid InvoiceId, string Description, int Quantity);
