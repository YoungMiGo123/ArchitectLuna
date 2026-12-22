namespace CatalogService.Features.Catalog.Categories.GetCategoryById;

public sealed record GetCategoryByIdResult(Guid Id, string Name, string Slug);
