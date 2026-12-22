using BillingService.Application.Common.Results;
using Mediator;


namespace BillingService.Application.Features.Invoices.VoidInvoice;

public sealed class VoidInvoiceHandler : IRequestHandler<VoidInvoiceCommand, Result<VoidInvoiceResult>>
{

    public async ValueTask<Result<VoidInvoiceResult>> Handle(VoidInvoiceCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        throw new NotImplementedException();
        // </architect:region>
    }
}
