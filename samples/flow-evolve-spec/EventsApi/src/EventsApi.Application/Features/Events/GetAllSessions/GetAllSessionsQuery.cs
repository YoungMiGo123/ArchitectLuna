using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.GetAllSessions;

public sealed record GetAllSessionsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllSessionsResult>>>;
