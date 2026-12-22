
using MembershipService.Features.Members.GetAllMembers.Contracts;


namespace MembershipService.Features.Members.GetAllMembers;

public static class GetAllMembersMappings
{


    public static GetAllMembersResponse ToResponse(this GetAllMembersResult result) =>
        new(result.Id, result.DisplayName, result.ExternalId, result.Email, result.Nickname, result.ReferredBy, result.LoyaltyPoints, result.Notes, result.IsActive, result.Age, result.MonthlyFee, result.LifetimeSpendCents, result.DateOfBirth, result.PreferredContactTime, result.JoinedAt, result.LastSeenUtc, result.MembershipNumber, result.CountryCode, result.Bio);

}
