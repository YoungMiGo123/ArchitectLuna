namespace TodoApi.Application.Features.Todos.GetAllTodos.Contracts;

public sealed record GetAllTodosResponse(Guid Id, string Title, bool Done);
