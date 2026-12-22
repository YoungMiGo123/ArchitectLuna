using ClinicBooking.Application.Common.Results;
using Mediator;

namespace ClinicBooking.Application.Features.Practitioners.GetAllPractitioners;

public sealed record GetAllPractitionersQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllPractitionersResult>>>;
