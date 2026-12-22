namespace TodoApi.Application.Features.Todos.CreateTodo.Contracts;

public sealed record CreateTodoRequest(string Title, bool Done);
