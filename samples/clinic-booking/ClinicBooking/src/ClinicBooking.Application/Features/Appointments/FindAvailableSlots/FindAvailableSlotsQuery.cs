using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.FindAvailableSlots;

public sealed record FindAvailableSlotsQuery(Guid PractitionerId, DateOnly Date) : IRequest<Result<FindAvailableSlotsResult>>;
