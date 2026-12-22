using FluentValidation;

namespace SupportDesk.Features.Tickets.CreateTicket;

public sealed class CreateTicketValidator : AbstractValidator<CreateTicketCommand>
{
    public CreateTicketValidator()
    {
        RuleFor(x => x.Subject).NotEmpty();
        RuleFor(x => x.RequesterEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.Priority).NotEmpty();
        RuleFor(x => x.Status).NotEmpty();
    }
}
