using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Agents.GetAllAgents;

public sealed record GetAllAgentsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllAgentsResult>>>;
