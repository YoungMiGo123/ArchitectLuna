namespace ShopApi.Features.Catalog.GetCategoryById.Contracts;

public sealed record GetCategoryByIdResponse(Guid Id, string Name, string Slug, Guid? ParentCategoryId);
