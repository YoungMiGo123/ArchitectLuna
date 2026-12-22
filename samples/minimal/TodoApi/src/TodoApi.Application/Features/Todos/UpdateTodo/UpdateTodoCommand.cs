using Mediator;
using TodoApi.Application.Common.Results;

namespace TodoApi.Application.Features.Todos.UpdateTodo;

public sealed record UpdateTodoCommand(Guid Id, string Title, bool Done) : IRequest<Result<UpdateTodoResult>>;
