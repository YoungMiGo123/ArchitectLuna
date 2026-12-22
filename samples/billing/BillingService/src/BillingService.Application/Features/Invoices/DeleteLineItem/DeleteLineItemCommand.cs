using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.DeleteLineItem;

public sealed record DeleteLineItemCommand(Guid Id) : IRequest<Result<DeleteLineItemResult>>;
