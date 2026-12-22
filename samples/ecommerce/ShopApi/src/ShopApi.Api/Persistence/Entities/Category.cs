using ShopApi.Persistence.Common;

namespace ShopApi.Persistence.Entities;

public sealed class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public Guid? ParentCategoryId { get; set; }
}
