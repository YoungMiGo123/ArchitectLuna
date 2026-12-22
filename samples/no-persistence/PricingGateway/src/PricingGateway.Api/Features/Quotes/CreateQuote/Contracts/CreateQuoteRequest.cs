namespace PricingGateway.Features.Quotes.CreateQuote.Contracts;

public sealed record CreateQuoteRequest(string ProductCode, int Quantity, decimal UnitPrice);
