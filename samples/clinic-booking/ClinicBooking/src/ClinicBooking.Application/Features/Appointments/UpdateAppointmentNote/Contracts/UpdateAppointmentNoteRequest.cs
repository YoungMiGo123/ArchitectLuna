namespace ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote.Contracts;

public sealed record UpdateAppointmentNoteRequest(Guid AppointmentId, Guid AuthorId, string Text);
