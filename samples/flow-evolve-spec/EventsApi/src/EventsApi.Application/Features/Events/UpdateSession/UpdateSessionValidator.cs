using FluentValidation;

namespace EventsApi.Application.Features.Events.UpdateSession;

public sealed class UpdateSessionValidator : AbstractValidator<UpdateSessionCommand>
{
    public UpdateSessionValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.EventId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
    }
}
