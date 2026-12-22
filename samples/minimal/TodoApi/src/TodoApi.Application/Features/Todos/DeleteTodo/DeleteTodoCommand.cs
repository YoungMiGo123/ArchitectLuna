using Mediator;
using TodoApi.Application.Common.Results;

namespace TodoApi.Application.Features.Todos.DeleteTodo;

public sealed record DeleteTodoCommand(Guid Id) : IRequest<Result<DeleteTodoResult>>;
