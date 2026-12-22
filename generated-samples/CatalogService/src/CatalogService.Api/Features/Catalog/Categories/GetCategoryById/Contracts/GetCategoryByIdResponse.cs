namespace CatalogService.Features.Catalog.Categories.GetCategoryById.Contracts;

public sealed record GetCategoryByIdResponse(Guid Id, string Name, string Slug);
