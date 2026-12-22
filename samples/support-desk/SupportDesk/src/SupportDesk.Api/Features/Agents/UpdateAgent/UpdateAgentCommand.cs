using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Agents.UpdateAgent;

public sealed record UpdateAgentCommand(Guid Id, string DisplayName, string Email, bool IsOnline) : IRequest<Result<UpdateAgentResult>>;
