using Mediator;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Persistence;
using TodoApi.Domain.Entities;


namespace TodoApi.Application.Features.Todos.CreateTodo;

public sealed class CreateTodoHandler : IRequestHandler<CreateTodoCommand, Result<CreateTodoResult>>
{

    private readonly IInMemoryStore store;

    public CreateTodoHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<CreateTodoResult>> Handle(CreateTodoCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = new Todo
        {
            Id = Guid.NewGuid(),
            Title = message.Title,
            Done = message.Done,
        };
        store.Save(entity.Id, entity);
        return Result<CreateTodoResult>.Success(new CreateTodoResult(entity.Id));
        // </architect:region>
    }
}
