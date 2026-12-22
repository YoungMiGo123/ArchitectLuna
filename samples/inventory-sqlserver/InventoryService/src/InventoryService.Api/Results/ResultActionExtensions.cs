using InventoryService.Api.Responses;
using InventoryService.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Api.Results;

public static class ResultActionExtensions
{
    public static IActionResult ToOkActionResponse<TValue, TResponse>(this Result<TValue> result, Func<TValue, TResponse> map)
    {
        return result.IsSuccess
            ? new OkObjectResult(ApiResponse.Success(map(result.Value)))
            : result.ToErrorActionResponse();
    }

    public static IActionResult ToCreatedActionResponse<TValue, TResponse>(
        this Result<TValue> result,
        Func<TValue, string> location,
        Func<TValue, TResponse> map)
    {
        return result.IsSuccess
            ? new CreatedResult(location(result.Value), ApiResponse.Success(map(result.Value)))
            : result.ToErrorActionResponse();
    }

    public static IActionResult ToNoContentActionResponse<TValue>(this Result<TValue> result)
    {
        return result.IsSuccess
            ? new NoContentResult()
            : result.ToErrorActionResponse();
    }

    public static IActionResult ToErrorActionResponse(this Result result)
    {
        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to an error response.");
        }

        var error = result.Error!;
        var apiError = new ApiError(error.Code, error.Message, ToErrorType(error.Type), (error as ValidationError)?.Failures);

        return new ObjectResult(ApiResponse.Failure<object?>(apiError)) { StatusCode = ToStatusCode(error.Type) };
    }

    public static IActionResult ToValidationActionErrorResponse(this FluentValidation.Results.ValidationResult validationResult)
    {
        var failures = validationResult.Errors
            .GroupBy(failure => failure.PropertyName)
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        var apiError = new ApiError("validation_failed", "One or more validation errors occurred.", "validation", failures);
        return new ObjectResult(ApiResponse.Failure<object?>(apiError)) { StatusCode = StatusCodes.Status400BadRequest };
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
