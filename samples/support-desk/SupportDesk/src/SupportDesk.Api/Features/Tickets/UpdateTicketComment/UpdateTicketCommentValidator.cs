using FluentValidation;

namespace SupportDesk.Features.Tickets.UpdateTicketComment;

public sealed class UpdateTicketCommentValidator : AbstractValidator<UpdateTicketCommentCommand>
{
    public UpdateTicketCommentValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.TicketId).NotEmpty();
        RuleFor(x => x.AuthorId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty();
    }
}
