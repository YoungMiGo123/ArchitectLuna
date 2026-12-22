namespace SupportDesk.Features.Tickets.CreateTicketComment.Contracts;

public sealed record CreateTicketCommentRequest(Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
