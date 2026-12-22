using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.CreateTicketComment;

public sealed class CreateTicketCommentHandler : IRequestHandler<CreateTicketCommentCommand, Result<CreateTicketCommentResult>>
{

    private readonly IDocumentSession session;

    public CreateTicketCommentHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<CreateTicketCommentResult>> Handle(CreateTicketCommentCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new TicketComment
        {
            Id = Guid.NewGuid(),
            TicketId = message.TicketId,
            AuthorId = message.AuthorId,
            Body = message.Body,
            IsInternal = message.IsInternal,
        };
        session.Store(entity);
        await session.SaveChangesAsync(cancellationToken);
        return Result<CreateTicketCommentResult>.Success(new CreateTicketCommentResult(entity.Id));
        // </architect:region>
    }
}
