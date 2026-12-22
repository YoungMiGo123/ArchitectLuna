namespace SupportDesk.Features.Tickets.GetAllTickets.Contracts;

public sealed record GetAllTicketsResponse(Guid Id, string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
