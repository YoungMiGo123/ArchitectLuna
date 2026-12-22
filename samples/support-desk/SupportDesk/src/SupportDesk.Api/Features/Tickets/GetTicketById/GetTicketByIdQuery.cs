using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.GetTicketById;

public sealed record GetTicketByIdQuery(Guid Id) : IRequest<Result<GetTicketByIdResult>>;
