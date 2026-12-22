using FluentValidation;

namespace ClinicBooking.Application.Features.Appointments.CancelAppointment;

public sealed class CancelAppointmentValidator : AbstractValidator<CancelAppointmentCommand>
{
    public CancelAppointmentValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.CancellationReason).NotEmpty().MaximumLength(500);
    }
}
