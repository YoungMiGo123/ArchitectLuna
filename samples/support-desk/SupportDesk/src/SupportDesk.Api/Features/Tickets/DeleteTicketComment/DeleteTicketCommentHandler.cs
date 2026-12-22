using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.DeleteTicketComment;

public sealed class DeleteTicketCommentHandler : IRequestHandler<DeleteTicketCommentCommand, Result<DeleteTicketCommentResult>>
{

    private readonly IDocumentSession session;

    public DeleteTicketCommentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<DeleteTicketCommentResult>> Handle(DeleteTicketCommentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<TicketComment>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<DeleteTicketCommentResult>.Failure(Error.NotFound($"TicketComment '{message.Id}' was not found."));
        }

        session.Delete<TicketComment>(message.Id);
        await session.SaveChangesAsync(cancellationToken);
        return Result<DeleteTicketCommentResult>.Success(new DeleteTicketCommentResult(message.Id));
        // </architect:region>
    }
}
