using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.CreateTicket;

public sealed class CreateTicketHandler : IRequestHandler<CreateTicketCommand, Result<CreateTicketResult>>
{

    private readonly IDocumentSession session;

    public CreateTicketHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<CreateTicketResult>> Handle(CreateTicketCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Ticket
        {
            Id = Guid.NewGuid(),
            Subject = message.Subject,
            RequesterEmail = message.RequesterEmail,
            Priority = message.Priority,
            Status = message.Status,
            AssignedAgentId = message.AssignedAgentId,
            OpenedAt = message.OpenedAt,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreateTicketResult>.Success(new CreateTicketResult(entity.Id));
        // </architect:region>
    }
}
