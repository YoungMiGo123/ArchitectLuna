using FluentValidation;

namespace ClinicBooking.Application.Features.Appointments.UpdateAppointment;

public sealed class UpdateAppointmentValidator : AbstractValidator<UpdateAppointmentCommand>
{
    public UpdateAppointmentValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.PatientId).NotEmpty();
        RuleFor(x => x.PractitionerId).NotEmpty();
        RuleFor(x => x.Status).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(1000);
    }
}
