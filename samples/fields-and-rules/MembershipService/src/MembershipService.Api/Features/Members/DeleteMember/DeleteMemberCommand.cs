using Mediator;
using MembershipService.Common.Results;

namespace MembershipService.Features.Members.DeleteMember;

public sealed record DeleteMemberCommand(Guid Id) : IRequest<Result<DeleteMemberResult>>;
