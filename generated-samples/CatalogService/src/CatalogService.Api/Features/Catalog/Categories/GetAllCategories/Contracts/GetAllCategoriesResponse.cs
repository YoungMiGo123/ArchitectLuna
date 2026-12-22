namespace CatalogService.Features.Catalog.Categories.GetAllCategories.Contracts;

public sealed record GetAllCategoriesResponse(Guid Id, string Name, string Slug);
