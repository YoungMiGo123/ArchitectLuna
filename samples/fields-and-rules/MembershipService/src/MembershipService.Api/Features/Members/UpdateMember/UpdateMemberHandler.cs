using Mediator;
using MembershipService.Common.Results;
using MembershipService.Persistence;
using MembershipService.Persistence.Entities;


namespace MembershipService.Features.Members.UpdateMember;

public sealed class UpdateMemberHandler : IRequestHandler<UpdateMemberCommand, Result<UpdateMemberResult>>
{

    private readonly InMemoryStore store;

    public UpdateMemberHandler(InMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateMemberResult>> Handle(UpdateMemberCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Member>(message.Id);
        if (entity is null)
        {
            return Result<UpdateMemberResult>.Failure(Error.NotFound($"Member '{message.Id}' was not found."));
        }

        entity.DisplayName = message.DisplayName;
        entity.ExternalId = message.ExternalId;
        entity.Email = message.Email;
        entity.Nickname = message.Nickname;
        entity.ReferredBy = message.ReferredBy;
        entity.LoyaltyPoints = message.LoyaltyPoints;
        entity.Notes = message.Notes;
        entity.IsActive = message.IsActive;
        entity.Age = message.Age;
        entity.MonthlyFee = message.MonthlyFee;
        entity.LifetimeSpendCents = message.LifetimeSpendCents;
        entity.DateOfBirth = message.DateOfBirth;
        entity.PreferredContactTime = message.PreferredContactTime;
        entity.JoinedAt = message.JoinedAt;
        entity.LastSeenUtc = message.LastSeenUtc;
        entity.MembershipNumber = message.MembershipNumber;
        entity.CountryCode = message.CountryCode;
        entity.Bio = message.Bio;
        store.Save(entity.Id, entity);
        return Result<UpdateMemberResult>.Success(new UpdateMemberResult(entity.Id));
        // </architect:region>
    }
}
