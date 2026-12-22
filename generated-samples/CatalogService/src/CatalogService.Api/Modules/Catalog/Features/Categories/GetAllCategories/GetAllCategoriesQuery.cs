namespace CatalogService.Modules.Catalog.Features.Categories.GetAllCategories;

public sealed record GetAllCategoriesQuery(int Page = 1, int PageSize = 20);
