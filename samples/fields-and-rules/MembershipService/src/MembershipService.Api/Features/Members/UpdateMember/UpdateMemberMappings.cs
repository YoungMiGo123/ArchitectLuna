
using MembershipService.Features.Members.UpdateMember.Contracts;


namespace MembershipService.Features.Members.UpdateMember;

public static class UpdateMemberMappings
{

    public static UpdateMemberCommand ToCommand(this UpdateMemberRequest request, Guid id) =>
        new(id, request.DisplayName, request.ExternalId, request.Email, request.Nickname, request.ReferredBy, request.LoyaltyPoints, request.Notes, request.IsActive, request.Age, request.MonthlyFee, request.LifetimeSpendCents, request.DateOfBirth, request.PreferredContactTime, request.JoinedAt, request.LastSeenUtc, request.MembershipNumber, request.CountryCode, request.Bio);



    public static UpdateMemberResponse ToResponse(this UpdateMemberResult result) =>
        new(result.Id);

}
