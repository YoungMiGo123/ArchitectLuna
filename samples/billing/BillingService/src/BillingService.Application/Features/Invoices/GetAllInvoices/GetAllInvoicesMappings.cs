
using BillingService.Application.Features.Invoices.GetAllInvoices.Contracts;


namespace BillingService.Application.Features.Invoices.GetAllInvoices;

public static class GetAllInvoicesMappings
{


    public static GetAllInvoicesResponse ToResponse(this GetAllInvoicesResult result) =>
        new(result.Id, result.CustomerId, result.AmountCents, result.Currency);

}
