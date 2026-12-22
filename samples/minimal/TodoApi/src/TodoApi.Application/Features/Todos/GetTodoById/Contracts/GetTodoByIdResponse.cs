namespace TodoApi.Application.Features.Todos.GetTodoById.Contracts;

public sealed record GetTodoByIdResponse(Guid Id, string Title, bool Done);
