using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.GetAppointmentById;

public sealed record GetAppointmentByIdQuery(Guid Id) : IRequest<Result<GetAppointmentByIdResult>>;
