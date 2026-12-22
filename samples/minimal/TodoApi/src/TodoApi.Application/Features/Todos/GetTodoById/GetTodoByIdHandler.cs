using Mediator;
using TodoApi.Application.Common.Results;
using TodoApi.Application.Persistence;
using TodoApi.Domain.Entities;


namespace TodoApi.Application.Features.Todos.GetTodoById;

public sealed class GetTodoByIdHandler : IRequestHandler<GetTodoByIdQuery, Result<GetTodoByIdResult>>
{

    private readonly IInMemoryStore store;

    public GetTodoByIdHandler(IInMemoryStore store)
    {
        this.store = store;
    }


    public async ValueTask<Result<GetTodoByIdResult>> Handle(GetTodoByIdQuery message, CancellationToken cancellationToken)
    {
        // <architect:region name="handler-body">
        var entity = store.Find<Todo>(message.Id);
        if (entity is null)
        {
            return Result<GetTodoByIdResult>.Failure(Error.NotFound($"Todo '{message.Id}' was not found."));
        }

        return Result<GetTodoByIdResult>.Success(new GetTodoByIdResult(entity.Id, entity.Title, entity.Done));
        // </architect:region>
    }
}
