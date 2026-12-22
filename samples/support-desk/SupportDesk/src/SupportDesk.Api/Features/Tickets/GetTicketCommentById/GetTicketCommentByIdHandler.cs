using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.GetTicketCommentById;

public sealed class GetTicketCommentByIdHandler : IRequestHandler<GetTicketCommentByIdQuery, Result<GetTicketCommentByIdResult>>
{

    private readonly IDocumentSession session;

    public GetTicketCommentByIdHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<GetTicketCommentByIdResult>> Handle(GetTicketCommentByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<TicketComment>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetTicketCommentByIdResult>.Failure(Error.NotFound($"TicketComment '{message.Id}' was not found."));
        }

        return Result<GetTicketCommentByIdResult>.Success(new GetTicketCommentByIdResult(entity.Id, entity.TicketId, entity.AuthorId, entity.Body, entity.IsInternal));
        // </architect:region>
    }
}
