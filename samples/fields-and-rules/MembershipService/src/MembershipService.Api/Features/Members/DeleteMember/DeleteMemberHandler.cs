using Mediator;
using MembershipService.Common.Results;
using MembershipService.Persistence;
using MembershipService.Persistence.Entities;


namespace MembershipService.Features.Members.DeleteMember;

public sealed class DeleteMemberHandler : IRequestHandler<DeleteMemberCommand, Result<DeleteMemberResult>>
{

    private readonly InMemoryStore store;

    public DeleteMemberHandler(InMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteMemberResult>> Handle(DeleteMemberCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Member>(message.Id);
        if (entity is null)
        {
            return Result<DeleteMemberResult>.Failure(Error.NotFound($"Member '{message.Id}' was not found."));
        }

        store.Remove<Member>(message.Id);
        return Result<DeleteMemberResult>.Success(new DeleteMemberResult(message.Id));
        // </architect:region>
    }
}
