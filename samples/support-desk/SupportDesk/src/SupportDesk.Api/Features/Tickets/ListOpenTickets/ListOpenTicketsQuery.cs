using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.ListOpenTickets;

public sealed record ListOpenTicketsQuery(Guid? AssignedAgentId) : IRequest<Result<ListOpenTicketsResult>>;
