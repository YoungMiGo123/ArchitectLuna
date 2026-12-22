using ApprovalsService.Api.Responses;
using ApprovalsService.Application.Common.Results;

namespace ApprovalsService.Api.Results;

public static class ResultExtensions
{
    public static IResult ToOkResponse<TValue, TResponse>(this Result<TValue> result, Func<TValue, TResponse> map)
    {
        return result.IsSuccess
            ? Microsoft.AspNetCore.Http.Results.Ok(ApiResponse.Success(map(result.Value)))
            : result.ToErrorResponse();
    }

    public static IResult ToCreatedResponse<TValue, TResponse>(
        this Result<TValue> result,
        Func<TValue, string> location,
        Func<TValue, TResponse> map)
    {
        return result.IsSuccess
            ? Microsoft.AspNetCore.Http.Results.Created(location(result.Value), ApiResponse.Success(map(result.Value)))
            : result.ToErrorResponse();
    }

    public static IResult ToNoContentResponse<TValue>(this Result<TValue> result)
    {
        return result.IsSuccess
            ? Microsoft.AspNetCore.Http.Results.NoContent()
            : result.ToErrorResponse();
    }

    /// <summary>A failed Result as RFC 7807 Problem Details: ValidationError → 400 with per-field errors, the rest by error type.</summary>
    public static IResult ToErrorResponse(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to an error response.");
        }

        var error = result.Error!;
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };

        // Fully qualified: this class's own namespace has a sibling "Results" *namespace*
        // (the Result pattern types), which shadows ASP.NET's Results class here.
        return error is ValidationError validation
            ? Microsoft.AspNetCore.Http.Results.ValidationProblem(
                validation.Failures.ToDictionary(pair => pair.Key, pair => pair.Value),
                detail: error.Message,
                title: "One or more validation errors occurred.",
                extensions: extensions)
            : Microsoft.AspNetCore.Http.Results.Problem(
                detail: error.Message,
                statusCode: ToStatusCode(error.Type),
                title: ToTitle(error.Type),
                extensions: extensions);
    }

    private static int ToStatusCode(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status500InternalServerError,
    };

    private static string ToTitle(ErrorType type) => type switch
    {
        ErrorType.Validation => "One or more validation errors occurred.",
        ErrorType.NotFound => "The resource was not found.",
        ErrorType.Conflict => "The request conflicts with the current state of the resource.",
        ErrorType.Unauthorized => "Authentication is required.",
        ErrorType.Forbidden => "Access to the resource is forbidden.",
        _ => "An unexpected error occurred.",
    };
}
