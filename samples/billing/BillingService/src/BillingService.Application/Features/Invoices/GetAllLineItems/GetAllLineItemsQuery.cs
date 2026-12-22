using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.GetAllLineItems;

public sealed record GetAllLineItemsQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllLineItemsResult>>>;
