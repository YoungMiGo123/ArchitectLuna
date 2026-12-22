using Mediator;
using MembershipService.Common.Results;
using MembershipService.Persistence;
using MembershipService.Persistence.Entities;


namespace MembershipService.Features.Members.CreateMember;

public sealed class CreateMemberHandler : IRequestHandler<CreateMemberCommand, Result<CreateMemberResult>>
{

    private readonly InMemoryStore store;

    public CreateMemberHandler(InMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateMemberResult>> Handle(CreateMemberCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Member
        {
            Id = Guid.NewGuid(),
            DisplayName = message.DisplayName,
            ExternalId = message.ExternalId,
            Email = message.Email,
            Nickname = message.Nickname,
            ReferredBy = message.ReferredBy,
            LoyaltyPoints = message.LoyaltyPoints,
            Notes = message.Notes,
            IsActive = message.IsActive,
            Age = message.Age,
            MonthlyFee = message.MonthlyFee,
            LifetimeSpendCents = message.LifetimeSpendCents,
            DateOfBirth = message.DateOfBirth,
            PreferredContactTime = message.PreferredContactTime,
            JoinedAt = message.JoinedAt,
            LastSeenUtc = message.LastSeenUtc,
            MembershipNumber = message.MembershipNumber,
            CountryCode = message.CountryCode,
            Bio = message.Bio,
        };
        store.Save(entity.Id, entity);
        return Result<CreateMemberResult>.Success(new CreateMemberResult(entity.Id));
        // </architect:region>
    }
}
