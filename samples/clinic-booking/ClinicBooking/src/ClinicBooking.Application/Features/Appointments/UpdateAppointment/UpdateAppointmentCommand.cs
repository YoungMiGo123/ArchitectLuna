using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.UpdateAppointment;

public sealed record UpdateAppointmentCommand(Guid Id, Guid PatientId, Guid PractitionerId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Status, string? Reason) : IRequest<Result<UpdateAppointmentResult>>;
