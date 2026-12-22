using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes;

public sealed record GetAllAppointmentNotesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllAppointmentNotesResult>>>;
