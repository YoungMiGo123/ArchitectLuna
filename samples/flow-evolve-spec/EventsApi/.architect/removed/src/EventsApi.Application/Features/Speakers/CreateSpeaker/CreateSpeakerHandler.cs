using EventsApi.Application.Common.Results;
using EventsApi.Application.Persistence;
using EventsApi.Domain.Entities;
using Mediator;


namespace EventsApi.Application.Features.Speakers.CreateSpeaker;

public sealed class CreateSpeakerHandler : IRequestHandler<CreateSpeakerCommand, Result<CreateSpeakerResult>>
{

    private readonly IInMemoryStore store;

    public CreateSpeakerHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateSpeakerResult>> Handle(CreateSpeakerCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        // CUSTOM: written by hand (recipe.sh) to show that code inside a region survives apply.
        var entity = new Speaker
        {
            Id = Guid.NewGuid(),
            FullName = message.FullName,
            Bio = message.Bio,
        };
        store.Save(entity.Id, entity);
        return Result<CreateSpeakerResult>.Success(new CreateSpeakerResult(entity.Id));
        // </architect:region>
    }
}
