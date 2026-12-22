namespace SupportDesk.Features.Agents.GetAgentById;

public sealed record GetAgentByIdResult(Guid Id, string DisplayName, string Email, bool IsOnline);
