
using BillingService.Application.Features.Invoices.VoidInvoice.Contracts;


namespace BillingService.Application.Features.Invoices.VoidInvoice;

public static class VoidInvoiceMappings
{

    public static VoidInvoiceCommand ToCommand(this VoidInvoiceRequest request, Guid id) =>
        new(id, request.Reason);



    public static VoidInvoiceResponse ToResponse(this VoidInvoiceResult result) =>
        new(result.Id);

}
