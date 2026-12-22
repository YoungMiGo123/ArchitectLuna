namespace ShopApi.Features.Catalog.GetCategoryById;

public sealed record GetCategoryByIdResult(Guid Id, string Name, string Slug, Guid? ParentCategoryId);
