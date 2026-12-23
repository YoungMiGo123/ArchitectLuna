using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Parts.UpdatePart;

public sealed record UpdatePartCommand(Guid Id, string Sku, string Name, long PriceCents, int StockQuantity) : IRequest<Result<UpdatePartResult>>;
