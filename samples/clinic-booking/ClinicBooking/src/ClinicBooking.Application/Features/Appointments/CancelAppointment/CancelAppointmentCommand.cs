using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.CancelAppointment;

public sealed record CancelAppointmentCommand(Guid Id, string CancellationReason) : IRequest<Result<CancelAppointmentResult>>;
