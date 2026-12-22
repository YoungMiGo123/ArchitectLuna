using MembershipService.Persistence.Common;

namespace MembershipService.Persistence.Entities;

public sealed class Member : BaseEntity
{
    public string DisplayName { get; set; } = string.Empty;

    public Guid ExternalId { get; set; }

    public string Email { get; set; } = string.Empty;

    public string? Nickname { get; set; }

    public Guid? ReferredBy { get; set; }

    public int? LoyaltyPoints { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; }

    public int Age { get; set; }

    public decimal MonthlyFee { get; set; }

    public long LifetimeSpendCents { get; set; }

    public DateOnly DateOfBirth { get; set; }

    public TimeOnly PreferredContactTime { get; set; }

    public DateTimeOffset JoinedAt { get; set; }

    public DateTime? LastSeenUtc { get; set; }

    public string MembershipNumber { get; set; } = string.Empty;

    public string CountryCode { get; set; } = string.Empty;

    public string? Bio { get; set; }
}
