using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.DeleteAppointmentNote;

public sealed record DeleteAppointmentNoteCommand(Guid Id) : IRequest<Result<DeleteAppointmentNoteResult>>;
