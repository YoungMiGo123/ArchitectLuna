namespace PricingGateway.Features.Quotes.GetAllQuotes;

public sealed record GetAllQuotesResult(Guid Id, string ProductCode, int Quantity, decimal UnitPrice);
