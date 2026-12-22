using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Agents.GetAgentById;

public sealed record GetAgentByIdQuery(Guid Id) : IRequest<Result<GetAgentByIdResult>>;
