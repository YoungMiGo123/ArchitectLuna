namespace SupportDesk.Features.Tickets.GetAllTicketComments;

public sealed record GetAllTicketCommentsResult(Guid Id, Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
