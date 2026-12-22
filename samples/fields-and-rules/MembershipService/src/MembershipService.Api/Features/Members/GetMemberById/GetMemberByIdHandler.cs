using Mediator;
using MembershipService.Common.Results;
using MembershipService.Persistence;
using MembershipService.Persistence.Entities;


namespace MembershipService.Features.Members.GetMemberById;

public sealed class GetMemberByIdHandler : IRequestHandler<GetMemberByIdQuery, Result<GetMemberByIdResult>>
{

    private readonly InMemoryStore store;

    public GetMemberByIdHandler(InMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetMemberByIdResult>> Handle(GetMemberByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Member>(message.Id);
        if (entity is null)
        {
            return Result<GetMemberByIdResult>.Failure(Error.NotFound($"Member '{message.Id}' was not found."));
        }

        return Result<GetMemberByIdResult>.Success(new GetMemberByIdResult(entity.Id, entity.DisplayName, entity.ExternalId, entity.Email, entity.Nickname, entity.ReferredBy, entity.LoyaltyPoints, entity.Notes, entity.IsActive, entity.Age, entity.MonthlyFee, entity.LifetimeSpendCents, entity.DateOfBirth, entity.PreferredContactTime, entity.JoinedAt, entity.LastSeenUtc, entity.MembershipNumber, entity.CountryCode, entity.Bio));
        // </architect:region>
    }
}
