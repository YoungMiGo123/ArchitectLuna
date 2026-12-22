using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.CreateTicketComment;

public sealed record CreateTicketCommentCommand(Guid TicketId, Guid AuthorId, string Body, bool IsInternal) : IRequest<Result<CreateTicketCommentResult>>;
