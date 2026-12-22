using FluentValidation;

namespace ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;

public sealed class UpdateAppointmentNoteValidator : AbstractValidator<UpdateAppointmentNoteCommand>
{
    public UpdateAppointmentNoteValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.AuthorId).NotEmpty();
        RuleFor(x => x.Text).NotEmpty();
    }
}
