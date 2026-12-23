using FluentValidation;

namespace AutoWorkshop.Application.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerValidator : AbstractValidator<UpdateCustomerCommand>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.MobileNumber).NotEmpty();
        RuleFor(x => x.PreferredContact).IsInEnum().WithMessage("Use one of: Email, Phone, WhatsApp.");
    }
}
