namespace SupportDesk.Features.Tickets.GetTicketCommentById;

public sealed record GetTicketCommentByIdResult(Guid Id, Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
