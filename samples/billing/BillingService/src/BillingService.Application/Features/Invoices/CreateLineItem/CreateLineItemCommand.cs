using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.CreateLineItem;

public sealed record CreateLineItemCommand(Guid InvoiceId, string Description, int Quantity) : IRequest<Result<CreateLineItemResult>>;
