using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.DeleteTicket;

public sealed class DeleteTicketHandler : IRequestHandler<DeleteTicketCommand, Result<DeleteTicketResult>>
{

    private readonly IDocumentSession session;

    public DeleteTicketHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<DeleteTicketResult>> Handle(DeleteTicketCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Ticket>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteTicketResult>.Failure(Error.NotFound($"Ticket '{message.Id}' was not found."));
        }

        session.Delete<Ticket>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeleteTicketResult>.Success(new DeleteTicketResult(message.Id));
        // </architect:region>
    }
}
