namespace ShopApi.Features.Catalog.GetAllCategories;

public sealed record GetAllCategoriesResult(Guid Id, string Name, string Slug, Guid? ParentCategoryId);
