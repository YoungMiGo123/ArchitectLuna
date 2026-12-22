namespace SupportDesk.Features.Agents.CreateAgent.Contracts;

public sealed record CreateAgentRequest(string DisplayName, string Email, bool IsOnline);
