using FluentValidation;

namespace SupportDesk.Features.Tickets.CreateTicketComment;

public sealed class CreateTicketCommentValidator : AbstractValidator<CreateTicketCommentCommand>
{
    public CreateTicketCommentValidator()
    {
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.AuthorId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty();
    }
}
