namespace ShopApi.Features.Catalog.SearchProducts.Contracts;

public sealed record SearchProductsResponse(string Term, Guid? CategoryId);
