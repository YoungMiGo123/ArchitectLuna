namespace ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes.Contracts;

public sealed record GetAllAppointmentNotesResponse(Guid Id, Guid AppointmentId, Guid AuthorId, string Text);
