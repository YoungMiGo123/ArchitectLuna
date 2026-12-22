using Mediator;
using MembershipService.Common.Results;
using MembershipService.Persistence;
using MembershipService.Persistence.Entities;


namespace MembershipService.Features.Members.GetAllMembers;

public sealed class GetAllMembersHandler : IRequestHandler<GetAllMembersQuery, Result<PagedResult<GetAllMembersResult>>>
{

    private readonly InMemoryStore store;

    public GetAllMembersHandler(InMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<PagedResult<GetAllMembersResult>>> Handle(GetAllMembersQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var page = message.Page <= 0 ? 1 : message.Page;
        var pageSize = message.PageSize <= 0 ? 20 : Math.Min(message.PageSize, 100);
        var all = store.GetAll<Member>();
        var totalCount = (long)all.Count;
        var items = all.OrderBy(entity => entity.Id).Skip((page - 1) * pageSize).Take(pageSize).Select(entity => new GetAllMembersResult(entity.Id, entity.DisplayName, entity.ExternalId, entity.Email, entity.Nickname, entity.ReferredBy, entity.LoyaltyPoints, entity.Notes, entity.IsActive, entity.Age, entity.MonthlyFee, entity.LifetimeSpendCents, entity.DateOfBirth, entity.PreferredContactTime, entity.JoinedAt, entity.LastSeenUtc, entity.MembershipNumber, entity.CountryCode, entity.Bio)).ToList();
        return Result<PagedResult<GetAllMembersResult>>.Success(new PagedResult<GetAllMembersResult>(items, page, pageSize, totalCount));
        // </architect:region>
    }
}
