using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.DeleteAppointment;

public sealed record DeleteAppointmentCommand(Guid Id) : IRequest<Result<DeleteAppointmentResult>>;
