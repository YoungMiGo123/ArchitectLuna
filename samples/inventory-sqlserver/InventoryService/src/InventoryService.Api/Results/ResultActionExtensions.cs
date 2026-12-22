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

    /// <summary>
    /// A failed Result as RFC 7807 Problem Details — the very same response the Minimal API
    /// style returns (ResultExtensions.ToErrorResponse), executed as an action result.
    /// </summary>
    public static IActionResult ToErrorActionResponse(this Result result) =>
        new HttpResultActionResult(result.ToErrorResponse());

    private sealed class HttpResultActionResult : IActionResult
    {
        private readonly IResult _result;

        public HttpResultActionResult(IResult result)
        {
            _result = result;
        }

        public Task ExecuteResultAsync(ActionContext context) => _result.ExecuteAsync(context.HttpContext);
    }
}
