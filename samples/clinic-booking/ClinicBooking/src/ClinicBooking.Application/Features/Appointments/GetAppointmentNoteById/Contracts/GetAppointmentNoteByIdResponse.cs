namespace ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById.Contracts;

public sealed record GetAppointmentNoteByIdResponse(Guid Id, Guid AppointmentId, Guid AuthorId, string Text);
