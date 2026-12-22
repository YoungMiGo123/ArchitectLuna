using Mediator;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Persistence;
using TodoApi.Domain.Entities;


namespace TodoApi.Application.Features.Todos.DeleteTodo;

public sealed class DeleteTodoHandler : IRequestHandler<DeleteTodoCommand, Result<DeleteTodoResult>>
{

    private readonly IInMemoryStore store;

    public DeleteTodoHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<DeleteTodoResult>> Handle(DeleteTodoCommand message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Todo>(message.Id);
        if (entity is null)
        {
            return Result<DeleteTodoResult>.Failure(Error.NotFound($"Todo '{message.Id}' was not found."));
        }

        store.Remove<Todo>(message.Id);
        return Result<DeleteTodoResult>.Success(new DeleteTodoResult(message.Id));
        // </architect:region>
    }
}
