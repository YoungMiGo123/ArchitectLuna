namespace SupportDesk.Features.Tickets.UpdateTicketComment.Contracts;

public sealed record UpdateTicketCommentRequest(Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
