namespace SupportDesk.Features.Tickets.UpdateTicket.Contracts;

public sealed record UpdateTicketRequest(string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
