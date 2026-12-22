using EventsApi.Application.Common.Results;
using Mediator;

namespace EventsApi.Application.Features.Events.GetAllEvents;

public sealed record GetAllEventsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllEventsResult>>>;
