namespace ApprovalsService.Api.Responses;

public sealed record ApiResponse<T>(
    bool Success,
    T? Payload,
    ApiError? Error);

public static class ApiResponse
{
    public static ApiResponse<T> Success<T>(T payload) => new(true, payload, null);

    public static ApiResponse<T> Failure<T>(ApiError error) => new(false, default, error);
}
