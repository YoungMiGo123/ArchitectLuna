using FluentValidation;

namespace ClinicBooking.Application.Features.Practitioners.UpdatePractitioner;

public sealed class UpdatePractitionerValidator : AbstractValidator<UpdatePractitionerCommand>
{
    public UpdatePractitionerValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty();
        RuleFor(x => x.Specialty).NotEmpty();
        RuleFor(x => x.ConsultationMinutes).InclusiveBetween(10, 120);
    }
}
