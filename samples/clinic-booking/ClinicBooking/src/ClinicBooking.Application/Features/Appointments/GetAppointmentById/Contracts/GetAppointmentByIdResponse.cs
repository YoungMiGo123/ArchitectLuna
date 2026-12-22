namespace ClinicBooking.Application.Features.Appointments.GetAppointmentById.Contracts;

public sealed record GetAppointmentByIdResponse(Guid Id, Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
