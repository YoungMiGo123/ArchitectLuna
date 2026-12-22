using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.ResolveTicket;

public sealed record ResolveTicketCommand(Guid Id, string Resolution) : IRequest<Result<ResolveTicketResult>>;
