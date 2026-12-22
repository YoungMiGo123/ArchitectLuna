using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.GetAllInvoices;

public sealed record GetAllInvoicesQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllInvoicesResult>>>;
