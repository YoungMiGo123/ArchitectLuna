using Mediator;
using TodoApi.Application.Common.Results;

namespace TodoApi.Application.Features.Todos.GetTodoById;

public sealed record GetTodoByIdQuery(Guid Id) : IRequest<Result<GetTodoByIdResult>>;
