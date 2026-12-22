
using BillingService.Application.Features.Invoices.CreateInvoice.Contracts;


namespace BillingService.Application.Features.Invoices.CreateInvoice;

public static class CreateInvoiceMappings
{

    public static CreateInvoiceCommand ToCommand(this CreateInvoiceRequest request) =>
        new(request.CustomerId, request.AmountCents, request.Currency);



    public static CreateInvoiceResponse ToResponse(this CreateInvoiceResult result) =>
        new(result.Id);

}
