namespace ClinicBooking.Application.Features.Appointments.FindAvailableSlots.Contracts;

public sealed record FindAvailableSlotsResponse(Guid PractitionerId, DateOnly Date);
