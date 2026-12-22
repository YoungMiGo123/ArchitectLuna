namespace ClinicBooking.Application.Features.Appointments.GetAppointmentById;

public sealed record GetAppointmentByIdResult(Guid Id, Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
