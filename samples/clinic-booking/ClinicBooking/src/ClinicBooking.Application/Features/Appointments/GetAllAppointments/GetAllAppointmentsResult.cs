namespace ClinicBooking.Application.Features.Appointments.GetAllAppointments;

public sealed record GetAllAppointmentsResult(Guid Id, Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
