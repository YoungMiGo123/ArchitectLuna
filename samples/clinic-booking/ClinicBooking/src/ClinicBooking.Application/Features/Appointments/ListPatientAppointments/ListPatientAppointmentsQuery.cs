using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.ListPatientAppointments;

public sealed record ListPatientAppointmentsQuery(Guid PatientId) : IRequest<Result<ListPatientAppointmentsResult>>;
