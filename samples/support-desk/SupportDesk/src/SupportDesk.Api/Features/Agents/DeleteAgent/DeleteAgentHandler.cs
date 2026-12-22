using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Agents.DeleteAgent;

public sealed class DeleteAgentHandler : IRequestHandler<DeleteAgentCommand, Result<DeleteAgentResult>>
{

    private readonly IDocumentSession session;

    public DeleteAgentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<DeleteAgentResult>> Handle(DeleteAgentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Agent>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteAgentResult>.Failure(Error.NotFound($"Agent '{message.Id}' was not found."));
        }

        session.Delete<Agent>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeleteAgentResult>.Success(new DeleteAgentResult(message.Id));
        // </architect:region>
    }
}
