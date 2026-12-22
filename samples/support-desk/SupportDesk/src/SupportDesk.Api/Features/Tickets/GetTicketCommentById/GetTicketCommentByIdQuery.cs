using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.GetTicketCommentById;

public sealed record GetTicketCommentByIdQuery(Guid Id) : IRequest<Result<GetTicketCommentByIdResult>>;
