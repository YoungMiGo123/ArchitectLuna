using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.CreateAppointment;

public sealed record CreateAppointmentCommand(Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason) : IRequest<Result<CreateAppointmentResult>>;
