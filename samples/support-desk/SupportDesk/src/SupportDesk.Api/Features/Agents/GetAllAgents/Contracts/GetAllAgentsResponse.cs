namespace SupportDesk.Features.Agents.GetAllAgents.Contracts;

public sealed record GetAllAgentsResponse(Guid Id, string DisplayName, string Email, bool IsOnline);
