using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.AssignTicket;

public sealed record AssignTicketCommand(Guid Id, Guid AgentId) : IRequest<Result<AssignTicketResult>>;
