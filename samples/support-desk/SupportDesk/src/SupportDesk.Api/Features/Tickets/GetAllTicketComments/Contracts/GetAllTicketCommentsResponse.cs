namespace SupportDesk.Features.Tickets.GetAllTicketComments.Contracts;

public sealed record GetAllTicketCommentsResponse(Guid Id, Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
