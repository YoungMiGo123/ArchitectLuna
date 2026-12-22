namespace SupportDesk.Features.Tickets.GetAllTickets;

public sealed record GetAllTicketsResult(Guid Id, string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
