
using MembershipService.Features.Members.CreateMember.Contracts;


namespace MembershipService.Features.Members.CreateMember;

public static class CreateMemberMappings
{

    public static CreateMemberCommand ToCommand(this CreateMemberRequest request) =>
        new(request.DisplayName, request.ExternalId, request.Email, request.Nickname, request.ReferredBy, request.LoyaltyPoints, request.Notes, request.IsActive, request.Age, request.MonthlyFee, request.LifetimeSpendCents, request.DateOfBirth, request.PreferredContactTime, request.JoinedAt, request.LastSeenUtc, request.MembershipNumber, request.CountryCode, request.Bio);



    public static CreateMemberResponse ToResponse(this CreateMemberResult result) =>
        new(result.Id);

}
