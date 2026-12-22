using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Agents.DeleteAgent;

public sealed record DeleteAgentCommand(Guid Id) : IRequest<Result<DeleteAgentResult>>;
