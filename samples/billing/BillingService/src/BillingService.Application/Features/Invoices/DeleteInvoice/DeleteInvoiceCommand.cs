using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.DeleteInvoice;

public sealed record DeleteInvoiceCommand(Guid Id) : IRequest<Result<DeleteInvoiceResult>>;
