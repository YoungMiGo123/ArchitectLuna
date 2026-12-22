namespace CatalogService.Features.Catalog.Products.GetAllProducts;

public sealed record GetAllProductsQuery(int Page = 1, int PageSize = 20);
