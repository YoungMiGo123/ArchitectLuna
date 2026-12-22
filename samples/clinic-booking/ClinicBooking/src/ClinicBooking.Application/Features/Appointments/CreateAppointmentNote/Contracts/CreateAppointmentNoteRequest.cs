namespace ClinicBooking.Application.Features.Appointments.CreateAppointmentNote.Contracts;

public sealed record CreateAppointmentNoteRequest(Guid AppointmentId, Guid AuthorId, string Text);
