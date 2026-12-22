using Mediator;
using MembershipService.Common.Results;

namespace MembershipService.Features.Members.GetAllMembers;

public sealed record GetAllMembersQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllMembersResult>>>;
