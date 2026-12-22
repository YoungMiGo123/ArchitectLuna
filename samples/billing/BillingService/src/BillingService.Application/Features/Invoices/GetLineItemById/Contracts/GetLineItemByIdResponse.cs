namespace BillingService.Application.Features.Invoices.GetLineItemById.Contracts;

public sealed record GetLineItemByIdResponse(Guid Id, Guid InvoiceId, string Description, int Quantity);
