namespace ClinicBooking.Application.Features.Appointments.RescheduleAppointment.Contracts;

public sealed record RescheduleAppointmentRequest(DateTimeOffset NewStartsAt, DateTimeOffset NewEndsAt);
