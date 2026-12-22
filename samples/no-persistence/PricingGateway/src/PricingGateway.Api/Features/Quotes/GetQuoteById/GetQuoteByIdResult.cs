namespace PricingGateway.Features.Quotes.GetQuoteById;

public sealed record GetQuoteByIdResult(Guid Id, string ProductCode, int Quantity, decimal UnitPrice);
