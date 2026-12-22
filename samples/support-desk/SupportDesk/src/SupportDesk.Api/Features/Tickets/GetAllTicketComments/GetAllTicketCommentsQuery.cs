using Mediator;
using SupportDesk.Common.Results;

namespace SupportDesk.Features.Tickets.GetAllTicketComments;

public sealed record GetAllTicketCommentsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllTicketCommentsResult>>>;
