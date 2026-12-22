namespace CatalogService.Modules.Catalog.Features.Categories.GetCategoryById;

public sealed record GetCategoryByIdResult(Guid Id, string Name, string Slug);
