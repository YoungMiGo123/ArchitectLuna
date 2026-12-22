namespace PricingGateway.Features.Quotes.GetQuoteById.Contracts;

public sealed record GetQuoteByIdResponse(Guid Id, string ProductCode, int Quantity, decimal UnitPrice);
