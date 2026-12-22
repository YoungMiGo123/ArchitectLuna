namespace SupportDesk.Features.Agents.UpdateAgent.Contracts;

public sealed record UpdateAgentRequest(string DisplayName, string Email, bool IsOnline);
