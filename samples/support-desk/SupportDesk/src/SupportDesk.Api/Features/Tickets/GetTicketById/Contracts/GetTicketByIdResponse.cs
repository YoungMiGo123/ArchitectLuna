namespace SupportDesk.Features.Tickets.GetTicketById.Contracts;

public sealed record GetTicketByIdResponse(Guid Id, string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
