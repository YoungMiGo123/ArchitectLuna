using FluentValidation;

namespace EventsApi.Application.Features.Events.UpdateEvent;

public sealed class UpdateEventValidator : AbstractValidator<UpdateEventCommand>
{
    public UpdateEventValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.Venue).NotEmpty();
        RuleFor(x => x.Capacity).GreaterThan(0);
    }
}
