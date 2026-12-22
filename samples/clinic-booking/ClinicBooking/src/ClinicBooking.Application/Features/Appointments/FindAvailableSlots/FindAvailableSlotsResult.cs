namespace ClinicBooking.Application.Features.Appointments.FindAvailableSlots;

public sealed record FindAvailableSlotsResult(Guid PractitionerId, DateOnly Date);
