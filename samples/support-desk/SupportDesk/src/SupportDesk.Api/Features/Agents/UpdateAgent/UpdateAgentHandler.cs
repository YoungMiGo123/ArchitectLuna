using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Agents.UpdateAgent;

public sealed class UpdateAgentHandler : IRequestHandler<UpdateAgentCommand, Result<UpdateAgentResult>>
{

    private readonly IDocumentSession session;

    public UpdateAgentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<UpdateAgentResult>> Handle(UpdateAgentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Agent>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateAgentResult>.Failure(Error.NotFound($"Agent '{message.Id}' was not found."));
        }

        entity.DisplayName = message.DisplayName;
        entity.Email = message.Email;
        entity.IsOnline = message.IsOnline;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdateAgentResult>.Success(new UpdateAgentResult(entity.Id));
        // </architect:region>
    }
}
