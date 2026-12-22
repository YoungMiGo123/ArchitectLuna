using FluentValidation;

namespace ClinicBooking.Application.Features.Appointments.RescheduleAppointment;

public sealed class RescheduleAppointmentValidator : AbstractValidator<RescheduleAppointmentCommand>
{
    public RescheduleAppointmentValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
