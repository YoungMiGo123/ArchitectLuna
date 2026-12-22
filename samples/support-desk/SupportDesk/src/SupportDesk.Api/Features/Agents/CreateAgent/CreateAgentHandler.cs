using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Agents.CreateAgent;

public sealed class CreateAgentHandler : IRequestHandler<CreateAgentCommand, Result<CreateAgentResult>>
{

    private readonly IDocumentSession session;

    public CreateAgentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<CreateAgentResult>> Handle(CreateAgentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Agent
        {
            Id = Guid.NewGuid(),
            DisplayName = message.DisplayName,
            Email = message.Email,
            IsOnline = message.IsOnline,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreateAgentResult>.Success(new CreateAgentResult(entity.Id));
        // </architect:region>
    }
}
