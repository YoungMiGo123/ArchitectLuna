using FluentValidation;

namespace AutoWorkshop.Application.Features.Customers.CreateCustomer;

public sealed class CreateCustomerValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.MobileNumber).NotEmpty();
        RuleFor(x => x.PreferredContact).IsInEnum().WithMessage("Use one of: Email, Phone, WhatsApp.");
    }
}
