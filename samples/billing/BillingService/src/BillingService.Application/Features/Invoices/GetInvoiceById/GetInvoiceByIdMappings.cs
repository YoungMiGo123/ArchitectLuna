
using BillingService.Application.Features.Invoices.GetInvoiceById.Contracts;


namespace BillingService.Application.Features.Invoices.GetInvoiceById;

public static class GetInvoiceByIdMappings
{


    public static GetInvoiceByIdResponse ToResponse(this GetInvoiceByIdResult result) =>
        new(result.Id, result.CustomerId, result.AmountCents, result.Currency);

}
