namespace PricingGateway.Features.Quotes.GetAllQuotes.Contracts;

public sealed record GetAllQuotesResponse(Guid Id, string ProductCode, int Quantity, decimal UnitPrice);
