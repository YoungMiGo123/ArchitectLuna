namespace CatalogService.Modules.Catalog.Features.Categories.UpdateCategory;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string Slug);
