namespace MembershipService.Features.Members.UpdateMember.Contracts;

public sealed record UpdateMemberRequest(string DisplayName, Guid ExternalId, string Email, string? Nickname, Guid? ReferredBy, int? LoyaltyPoints, string? Notes, bool IsActive, int Age, decimal MonthlyFee, long LifetimeSpendCents, DateOnly DateOfBirth, TimeOnly PreferredContactTime, DateTimeOffset JoinedAt, DateTime? LastSeenUtc, string MembershipNumber, string CountryCode, string? Bio);
