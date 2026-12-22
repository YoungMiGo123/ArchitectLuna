using Marten;
using Mediator;
using SupportDesk.Common.Results;
using SupportDesk.Persistence.Documents;


namespace SupportDesk.Features.Tickets.GetTicketById;

public sealed class GetTicketByIdHandler : IRequestHandler<GetTicketByIdQuery, Result<GetTicketByIdResult>>
{

    private readonly IDocumentSession session;

    public GetTicketByIdHandler(IDocumentSession session)
    {
        this.session = session;
    }


    public async ValueTask<Result<GetTicketByIdResult>> Handle(GetTicketByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = await session.LoadAsync<Ticket>(message.Id, cancellationToken);
        if (entity is null)
        {
            return Result<GetTicketByIdResult>.Failure(Error.NotFound($"Ticket '{message.Id}' was not found."));
        }

        return Result<GetTicketByIdResult>.Success(new GetTicketByIdResult(entity.Id, entity.Subject, entity.RequesterEmail, entity.Priority, entity.Status, entity.AssignedAgentId, entity.OpenedAt));
        // </architect:region>
    }
}
