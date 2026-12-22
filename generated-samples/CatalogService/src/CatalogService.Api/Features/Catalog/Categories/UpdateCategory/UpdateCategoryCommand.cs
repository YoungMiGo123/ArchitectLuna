namespace CatalogService.Features.Catalog.Categories.UpdateCategory;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string Slug);
