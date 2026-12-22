
using MembershipService.Features.Members.GetMemberById.Contracts;


namespace MembershipService.Features.Members.GetMemberById;

public static class GetMemberByIdMappings
{


    public static GetMemberByIdResponse ToResponse(this GetMemberByIdResult result) =>
        new(result.Id, result.DisplayName, result.ExternalId, result.Email, result.Nickname, result.ReferredBy, result.LoyaltyPoints, result.Notes, result.IsActive, result.Age, result.MonthlyFee, result.LifetimeSpendCents, result.DateOfBirth, result.PreferredContactTime, result.JoinedAt, result.LastSeenUtc, result.MembershipNumber, result.CountryCode, result.Bio);

}
