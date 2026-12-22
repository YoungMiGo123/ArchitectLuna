using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.UpdateTicket;

public sealed record UpdateTicketCommand(Guid Id, string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt) : IRequest<Result<UpdateTicketResult>>;
