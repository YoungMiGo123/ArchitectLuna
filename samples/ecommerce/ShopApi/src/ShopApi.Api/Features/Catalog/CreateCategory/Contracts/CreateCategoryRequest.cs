namespace ShopApi.Features.Catalog.CreateCategory.Contracts;

public sealed record CreateCategoryRequest(string Name, string Slug, Guid? ParentCategoryId);
