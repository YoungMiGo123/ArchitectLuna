using BillingService.Application.Common.Results;
using Mediator;

namespace BillingService.Application.Features.Invoices.GetLineItemById;

public sealed record GetLineItemByIdQuery(Guid Id) : IRequest<Result<GetLineItemByIdResult>>;
