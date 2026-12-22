using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.UpdateTicketComment;

public sealed record UpdateTicketCommentCommand(Guid Id, Guid TicketId, Guid AuthorId, string Body, bool IsInternal) : IRequest<Result<UpdateTicketCommentResult>>;
