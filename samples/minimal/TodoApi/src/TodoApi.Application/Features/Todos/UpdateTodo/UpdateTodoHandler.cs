using Mediator;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Persistence;
using TodoApi.Domain.Entities;


namespace TodoApi.Application.Features.Todos.UpdateTodo;

public sealed class UpdateTodoHandler : IRequestHandler<UpdateTodoCommand, Result<UpdateTodoResult>>
{

    private readonly IInMemoryStore store;

    public UpdateTodoHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<UpdateTodoResult>> Handle(UpdateTodoCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Todo>(message.Id);
        if (entity is null)
        {
            return Result<UpdateTodoResult>.Failure(Error.NotFound($"Todo '{message.Id}' was not found."));
        }

        entity.Title = message.Title;
        entity.Done = message.Done;
        store.Save(entity.Id, entity);
        return Result<UpdateTodoResult>.Success(new UpdateTodoResult(entity.Id));
        // </architect:region>
    }
}
