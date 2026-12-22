namespace CatalogService.Features.Categories.GetCategoryById.Contracts;

public sealed record GetCategoryByIdResponse(Guid Id, string Name, string Slug);
