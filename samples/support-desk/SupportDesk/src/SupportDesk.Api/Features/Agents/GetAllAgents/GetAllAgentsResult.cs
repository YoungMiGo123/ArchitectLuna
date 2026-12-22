namespace SupportDesk.Features.Agents.GetAllAgents;

public sealed record GetAllAgentsResult(Guid Id, string DisplayName, string Email, bool IsOnline);
