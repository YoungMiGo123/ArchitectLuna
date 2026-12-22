namespace ShopApi.Features.Catalog.SearchProducts;

public sealed record SearchProductsResult(string Term, Guid? CategoryId);
