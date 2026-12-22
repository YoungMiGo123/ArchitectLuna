using InventoryService.Api.Responses;
using InventoryService.Application.Common.Results;

namespace InventoryService.Api.Results;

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

    public static IResult ToErrorResponse(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to an error response.");
        }

        var error = result.Error!;
        var apiError = new ApiError(error.Code, error.Message, ToErrorType(error.Type), (error as ValidationError)?.Failures);

        // Fully qualified: this class's own namespace has a sibling "Results" *namespace*
        // (the Result pattern types), which shadows ASP.NET's Results class here.
        return Microsoft.AspNetCore.Http.Results.Json(ApiResponse.Failure<object?>(apiError), statusCode: ToStatusCode(error.Type));
    }

    public static IResult ToValidationErrorResponse(this FluentValidation.Results.ValidationResult validationResult)
    {
        var failures = validationResult.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        var apiError = new ApiError("validation_failed", "One or more validation errors occurred.", "validation", failures);
        return Microsoft.AspNetCore.Http.Results.Json(ApiResponse.Failure<object?>(apiError), statusCode: StatusCodes.Status400BadRequest);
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

    private static string ToErrorType(ErrorType type) => type switch
    {
        ErrorType.Validation => "validation",
        ErrorType.NotFound => "not_found",
        ErrorType.Conflict => "conflict",
        ErrorType.Unauthorized => "unauthorized",
        ErrorType.Forbidden => "forbidden",
        _ => "unexpected",
    };
}
