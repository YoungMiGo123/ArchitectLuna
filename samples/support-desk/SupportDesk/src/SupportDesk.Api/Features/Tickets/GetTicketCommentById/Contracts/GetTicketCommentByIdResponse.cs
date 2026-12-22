namespace SupportDesk.Features.Tickets.GetTicketCommentById.Contracts;

public sealed record GetTicketCommentByIdResponse(Guid Id, Guid TicketId, Guid AuthorId, string Body, bool IsInternal);
