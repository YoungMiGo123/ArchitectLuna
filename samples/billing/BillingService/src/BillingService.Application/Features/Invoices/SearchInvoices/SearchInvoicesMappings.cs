
using BillingService.Application.Features.Invoices.SearchInvoices.Contracts;


namespace BillingService.Application.Features.Invoices.SearchInvoices;

public static class SearchInvoicesMappings
{


    public static SearchInvoicesResponse ToResponse(this SearchInvoicesResult result) =>
        new(result.CustomerId);

}
