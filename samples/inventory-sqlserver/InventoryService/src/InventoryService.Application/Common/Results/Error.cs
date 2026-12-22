namespace InventoryService.Application.Common.Results;

public enum ErrorType
{
    Validation,
    NotFound,
    Conflict,
    Unauthorized,
    Forbidden,
    Unexpected,
}

public record Error(ErrorType Type, string Code, string Message)
{
    public static Error Validation(string message) => new(ErrorType.Validation, "validation_failed", message);

    public static Error NotFound(string message) => new(ErrorType.NotFound, "not_found", message);

    public static Error Conflict(string message) => new(ErrorType.Conflict, "conflict", message);

    public static Error Unauthorized(string message) => new(ErrorType.Unauthorized, "unauthorized", message);

    public static Error Forbidden(string message) => new(ErrorType.Forbidden, "forbidden", message);

    public static Error Unexpected(string message) => new(ErrorType.Unexpected, "unexpected", message);
}
