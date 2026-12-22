using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.GetAllAppointments;

public sealed record GetAllAppointmentsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllAppointmentsResult>>>;
