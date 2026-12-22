using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.UpdateLineItem;

public sealed record UpdateLineItemCommand(Guid Id, Guid InvoiceId, string Description, int Quantity) : IRequest<Result<UpdateLineItemResult>>;
