using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Agents.GetAgentById;

public sealed class GetAgentByIdHandler : IRequestHandler<GetAgentByIdQuery, Result<GetAgentByIdResult>>
{

    private readonly IDocumentSession session;

    public GetAgentByIdHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<GetAgentByIdResult>> Handle(GetAgentByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Agent>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetAgentByIdResult>.Failure(Error.NotFound($"Agent '{message.Id}' was not found."));
        }

        return Result<GetAgentByIdResult>.Success(new GetAgentByIdResult(entity.Id, entity.DisplayName, entity.Email, entity.IsOnline));
        // </architect:region>
    }
}
