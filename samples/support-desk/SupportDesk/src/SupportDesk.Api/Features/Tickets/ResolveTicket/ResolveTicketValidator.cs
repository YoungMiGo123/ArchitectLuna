using FluentValidation;

namespace SupportDesk.Features.Tickets.ResolveTicket;

public sealed class ResolveTicketValidator : AbstractValidator<ResolveTicketCommand>
{
    public ResolveTicketValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Resolution).NotEmpty();
    }
}
