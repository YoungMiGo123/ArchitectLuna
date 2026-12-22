using FluentValidation;

namespace EventsApi.Application.Features.Events.CreateEvent;

public sealed class CreateEventValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventValidator()
    {
        RuleFor(x => x.Title).NotEmpty();
        RuleFor(x => x.Venue).NotEmpty();
        RuleFor(x => x.Capacity).GreaterThan(0);
    }
}
