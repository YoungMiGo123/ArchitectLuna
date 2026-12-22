namespace ClinicBooking.Application.Features.Appointments.GetAllAppointments.Contracts;

public sealed record GetAllAppointmentsResponse(Guid Id, Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason);
