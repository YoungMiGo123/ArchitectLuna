namespace ShopApi.Features.Catalog.UpdateCategory.Contracts;

public sealed record UpdateCategoryRequest(string Name, string Slug, Guid? ParentCategoryId);
