namespace SupportDesk.Features.Tickets.CreateTicket.Contracts;

public sealed record CreateTicketRequest(string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt);
