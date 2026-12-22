using Mediator;
using TodoApi.Application.Common.Results;

namespace TodoApi.Application.Features.Todos.GetAllTodos;

public sealed record GetAllTodosQuery(int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<GetAllTodosResult>>>;
