namespace ClinicBooking.Application.Features.Appointments.UpdateAppointment.Contracts;

public sealed record UpdateAppointmentRequest(Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
