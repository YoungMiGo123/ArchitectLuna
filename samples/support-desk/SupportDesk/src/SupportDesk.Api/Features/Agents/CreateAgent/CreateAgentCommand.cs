using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Agents.CreateAgent;

public sealed record CreateAgentCommand(string DisplayName, string Email, bool IsOnline) : IRequest<Result<CreateAgentResult>>;
