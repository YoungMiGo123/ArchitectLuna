using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.UpdateTicketComment;

public sealed class UpdateTicketCommentHandler : IRequestHandler<UpdateTicketCommentCommand, Result<UpdateTicketCommentResult>>
{

    private readonly IDocumentSession session;

    public UpdateTicketCommentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<UpdateTicketCommentResult>> Handle(UpdateTicketCommentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<TicketComment>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<UpdateTicketCommentResult>.Failure(Error.NotFound($"TicketComment '{message.Id}' was not found."));
        }

        entity.TicketId = message.TicketId;
        entity.AuthorId = message.AuthorId;
        entity.Body = message.Body;
        entity.IsInternal = message.IsInternal;
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<UpdateTicketCommentResult>.Success(new UpdateTicketCommentResult(entity.Id));
        // </architect:region>
    }
}
