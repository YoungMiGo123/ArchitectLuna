using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.RescheduleAppointment;

public sealed record RescheduleAppointmentCommand(Guid Id, DateTimeOffset NewStartsAt, DateTimeOffset NewEndsAt) : IRequest<Result<RescheduleAppointmentResult>>;
