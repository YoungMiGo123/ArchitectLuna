using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.CreateTicket;

public sealed record CreateTicketCommand(string Subject, string RequesterEmail, string Priority, string Status, Guid? AssignedAgentId, DateTimeOffset OpenedAt) : IRequest<Result<CreateTicketResult>>;
