using AutoWorkshop.Application.Common.Results;
using Mediator;

namespace AutoWorkshop.Application.Features.Parts.CreatePart;

public sealed record CreatePartCommand(string Sku, string Name, long PriceCents, int StockQuantity) : IRequest<Result<CreatePartResult>>;
