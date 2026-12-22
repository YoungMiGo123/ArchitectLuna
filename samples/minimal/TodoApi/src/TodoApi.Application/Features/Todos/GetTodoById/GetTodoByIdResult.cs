namespace TodoApi.Application.Features.Todos.GetTodoById;

public sealed record GetTodoByIdResult(Guid Id, string Title, bool Done);
