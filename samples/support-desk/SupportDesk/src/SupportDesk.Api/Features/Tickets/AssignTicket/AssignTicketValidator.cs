using FluentValidation;

namespace SupportDesk.Features.Tickets.AssignTicket;

public sealed class AssignTicketValidator : AbstractValidator<AssignTicketCommand>
{
    public AssignTicketValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.AgentId).NotEmpty();
    }
}
