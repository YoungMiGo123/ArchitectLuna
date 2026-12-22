using ShopApi.Persistence.Common;

namespace ShopApi.Persistence.Entities;

public sealed class Customer : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool MarketingOptIn { get; set; }
}
