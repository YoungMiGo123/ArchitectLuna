using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.CreateAppointmentNote;

public sealed record CreateAppointmentNoteCommand(Guid AppointmentId, Guid AuthorId, string Text) : IRequest<Result<CreateAppointmentNoteResult>>;
