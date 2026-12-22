namespace ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById;

public sealed record GetAppointmentNoteByIdResult(Guid Id, Guid AppointmentId, Guid AuthorId, string Text);
