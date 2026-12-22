using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.UpdateTicket;

public sealed class UpdateTicketHandler : IRequestHandler<UpdateTicketCommand, Result<UpdateTicketResult>>
{

    private readonly IDocumentSession session;

    public UpdateTicketHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<UpdateTicketResult>> Handle(UpdateTicketCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Ticket>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateTicketResult>.Failure(Error.NotFound($"Ticket '{message.Id}' was not found."));
        }

        entity.Subject = message.Subject;
        entity.RequesterEmail = message.RequesterEmail;
        entity.Priority = message.Priority;
        entity.Status = message.Status;
        entity.AssignedAgentId = message.AssignedAgentId;
        entity.OpenedAt = message.OpenedAt;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdateTicketResult>.Success(new UpdateTicketResult(entity.Id));
        // </architect:region>
    }
}
