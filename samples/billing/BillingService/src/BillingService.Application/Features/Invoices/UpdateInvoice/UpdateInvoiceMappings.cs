
using BillingService.Application.Features.Invoices.UpdateInvoice.Contracts;


namespace BillingService.Application.Features.Invoices.UpdateInvoice;

public static class UpdateInvoiceMappings
{

    public static UpdateInvoiceCommand ToCommand(this UpdateInvoiceRequest request, Guid id) =>
        new(id, request.CustomerId, request.AmountCents, request.Currency);



    public static UpdateInvoiceResponse ToResponse(this UpdateInvoiceResult result) =>
        new(result.Id);

}
