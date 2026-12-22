using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;

public sealed record UpdateAppointmentNoteCommand(Guid Id, Guid AppointmentId, Guid AuthorId, string Text) : IRequest<Result<UpdateAppointmentNoteResult>>;
