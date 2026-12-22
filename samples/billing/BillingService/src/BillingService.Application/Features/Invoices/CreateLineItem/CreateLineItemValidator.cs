using FluentValidation;

namespace BillingService.Application.Features.Invoices.CreateLineItem;

public sealed class CreateLineItemValidator : AbstractValidator<CreateLineItemCommand>
{
    public CreateLineItemValidator()
    {
        RuleFor(x => x.InvoiceId).NotEmpty();
        RuleFor(x => x.Description).NotEmpty();
    }
}
