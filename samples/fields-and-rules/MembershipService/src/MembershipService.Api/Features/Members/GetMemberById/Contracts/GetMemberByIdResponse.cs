namespace MembershipService.Features.Members.GetMemberById.Contracts;

public sealed record GetMemberByIdResponse(Guid Id, string DisplayName, Guid ExternalId, string Email, string? Nickname, Guid? ReferredBy, int? LoyaltyPoints, string? Notes, bool IsActive, int Age, decimal MonthlyFee, long LifetimeSpendCents, DateOnly DateOfBirth, TimeOnly PreferredContactTime, DateTimeOffset JoinedAt, DateTime? LastSeenUtc, string MembershipNumber, string CountryCode, string? Bio);
