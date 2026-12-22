using FluentValidation;

namespace BillingService.Application.Features.Invoices.VoidInvoice;

public sealed class VoidInvoiceValidator : AbstractValidator<VoidInvoiceCommand>
{
    public VoidInvoiceValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty();
    }
}
