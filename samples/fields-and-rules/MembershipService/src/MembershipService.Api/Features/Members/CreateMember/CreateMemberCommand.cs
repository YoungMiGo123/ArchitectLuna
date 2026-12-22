using Mediator;
using MembershipService.Common.Results;

namespace MembershipService.Features.Members.CreateMember;

public sealed record CreateMemberCommand(string DisplayName, Guid ExternalId, string Email, string? Nickname, Guid? ReferredBy, int? LoyaltyPoints, string? Notes, bool IsActive, int Age, decimal MonthlyFee, long LifetimeSpendCents, DateOnly DateOfBirth, TimeOnly PreferredContactTime, DateTimeOffset JoinedAt, DateTime? LastSeenUtc, string MembershipNumber, string CountryCode, string? Bio) : IRequest<Result<CreateMemberResult>>;
