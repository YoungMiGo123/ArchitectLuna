using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.UpdateInvoice;

public sealed record UpdateInvoiceCommand(Guid Id, Guid CustomerId, long AmountCents, string Currency) : IRequest<Result<UpdateInvoiceResult>>;
