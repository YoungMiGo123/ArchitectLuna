using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById;

public sealed record GetAppointmentNoteByIdQuery(Guid Id) : IRequest<Result<GetAppointmentNoteByIdResult>>;
