namespace CatalogService.Modules.Catalog.Features.Categories.GetAllCategories.Contracts;

public sealed record GetAllCategoriesResponse(Guid Id, string Name, string Slug);
