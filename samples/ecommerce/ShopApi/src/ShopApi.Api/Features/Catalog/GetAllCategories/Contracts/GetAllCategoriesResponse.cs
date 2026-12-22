namespace ShopApi.Features.Catalog.GetAllCategories.Contracts;

public sealed record GetAllCategoriesResponse(Guid Id, string Name, string Slug, Guid? ParentCategoryId);
