namespace CatalogService.Features.Catalog.Categories.GetAllCategories;

public sealed record GetAllCategoriesQuery(int Page = 1, int PageSize = 20);
