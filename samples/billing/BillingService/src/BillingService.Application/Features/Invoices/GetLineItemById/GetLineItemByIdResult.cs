namespace BillingService.Application.Features.Invoices.GetLineItemById;

public sealed record GetLineItemByIdResult(Guid Id, Guid InvoiceId, string Description, int Quantity);
