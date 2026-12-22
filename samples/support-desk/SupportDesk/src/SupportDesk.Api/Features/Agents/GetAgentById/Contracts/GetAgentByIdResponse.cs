namespace SupportDesk.Features.Agents.GetAgentById.Contracts;

public sealed record GetAgentByIdResponse(Guid Id, string DisplayName, string Email, bool IsOnline);
