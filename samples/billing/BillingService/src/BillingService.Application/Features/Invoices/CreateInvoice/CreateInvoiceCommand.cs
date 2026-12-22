using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.CreateInvoice;

public sealed record CreateInvoiceCommand(Guid CustomerId, long AmountCents, string Currency) : IRequest<Result<CreateInvoiceResult>>;
