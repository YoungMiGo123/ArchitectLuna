using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.GetAllTickets;

public sealed record GetAllTicketsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllTicketsResult>>>;
