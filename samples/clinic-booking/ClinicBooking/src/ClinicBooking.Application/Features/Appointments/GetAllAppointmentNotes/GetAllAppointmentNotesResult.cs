namespace ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes;

public sealed record GetAllAppointmentNotesResult(Guid Id, Guid AppointmentId, Guid AuthorId, string Text);
