using FluentValidation;

namespace BillingService.Application.Features.Invoices.UpdateLineItem;

public sealed class UpdateLineItemValidator : AbstractValidator<UpdateLineItemCommand>
{
    public UpdateLineItemValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
    }
}
