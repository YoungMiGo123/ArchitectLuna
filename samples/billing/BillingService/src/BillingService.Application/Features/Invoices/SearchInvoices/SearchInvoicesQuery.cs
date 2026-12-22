using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.SearchInvoices;

public sealed record SearchInvoicesQuery(Guid CustomerId) : IRequest<Result<SearchInvoicesResult>>;
