using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Patients.GetAllPatients;

public sealed record GetAllPatientsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllPatientsResult>>>;
