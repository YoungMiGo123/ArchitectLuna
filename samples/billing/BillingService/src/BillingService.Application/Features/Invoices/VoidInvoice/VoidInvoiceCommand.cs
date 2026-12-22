using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.VoidInvoice;

public sealed record VoidInvoiceCommand(Guid Id, string Reason) : IRequest<Result<VoidInvoiceResult>>;
