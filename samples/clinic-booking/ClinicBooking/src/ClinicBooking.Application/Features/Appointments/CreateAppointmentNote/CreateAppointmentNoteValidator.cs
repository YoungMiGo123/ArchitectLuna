using FluentValidation;

namespace ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;

public sealed class CreateAppointmentNoteValidator : AbstractValidator<CreateAppointmentNoteCommand>
{
    public CreateAppointmentNoteValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.AuthorId).NotEmpty();
        RuleFor(x => x.Text).NotEmpty();
    }
}
