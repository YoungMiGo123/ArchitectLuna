using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.DeleteTicketComment;

public sealed record DeleteTicketCommentCommand(Guid Id) : IRequest<Result<DeleteTicketCommentResult>>;
