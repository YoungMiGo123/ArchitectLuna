using Mediator;
using TodoApi.Application.Common.Results;

namespace TodoApi.Application.Features.Todos.CreateTodo;

public sealed record CreateTodoCommand(string Title, bool Done) : IRequest<Result<CreateTodoResult>>;
