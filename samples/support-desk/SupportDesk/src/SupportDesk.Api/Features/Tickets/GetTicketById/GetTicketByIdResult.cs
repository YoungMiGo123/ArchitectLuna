namespace SupportDesk.Features.Tickets.GetTicketById;

public sealed record GetTicketByIdResult(Guid Id, string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
