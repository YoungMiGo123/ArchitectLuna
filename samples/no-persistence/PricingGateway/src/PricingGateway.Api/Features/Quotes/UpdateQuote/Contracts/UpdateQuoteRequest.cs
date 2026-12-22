namespace PricingGateway.Features.Quotes.UpdateQuote.Contracts;

public sealed record UpdateQuoteRequest(string ProductCode, int Quantity, decimal UnitPrice);
