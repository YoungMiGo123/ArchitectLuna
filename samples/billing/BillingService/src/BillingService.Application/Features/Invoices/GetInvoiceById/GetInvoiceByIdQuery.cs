using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.GetInvoiceById;

public sealed record GetInvoiceByIdQuery(Guid Id) : IRequest<Result<GetInvoiceByIdResult>>;
