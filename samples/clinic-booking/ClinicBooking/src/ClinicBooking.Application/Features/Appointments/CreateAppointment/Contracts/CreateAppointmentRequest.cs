namespace ClinicBooking.Application.Features.Appointments.CreateAppointment.Contracts;

public sealed record CreateAppointmentRequest(Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
