using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.DeleteTicket;

public sealed record DeleteTicketCommand(Guid Id) : IRequest<Result<DeleteTicketResult>>;
