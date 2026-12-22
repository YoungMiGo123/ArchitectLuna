namespace TodoApi.Application.Features.Todos.GetAllTodos;

public sealed record GetAllTodosResult(Guid Id, string Title, bool Done);
