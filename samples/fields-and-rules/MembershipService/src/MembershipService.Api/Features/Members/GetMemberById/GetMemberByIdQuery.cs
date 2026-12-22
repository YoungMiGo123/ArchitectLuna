using Mediator;
using MembershipService.Common.Results;

namespace MembershipService.Features.Members.GetMemberById;

public sealed record GetMemberByIdQuery(Guid Id) : IRequest<Result<GetMemberByIdResult>>;
