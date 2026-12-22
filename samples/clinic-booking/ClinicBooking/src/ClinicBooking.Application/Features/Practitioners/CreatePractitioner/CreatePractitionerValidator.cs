using FluentValidation;

namespace ClinicBooking.Application.Features.Practitioners.CreatePractitioner;

public sealed class CreatePractitionerValidator : AbstractValidator<CreatePractitionerCommand>
{
    public CreatePractitionerValidator()
    {
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.Specialty).NotEmpty();
        RuleFor(x => x.ConsultationMinutes).InclusiveBetween(10, 120);
    }
}
