namespace TodoApi.Application.Features.Todos.UpdateTodo.Contracts;

public sealed record UpdateTodoRequest(string Title, bool Done);
