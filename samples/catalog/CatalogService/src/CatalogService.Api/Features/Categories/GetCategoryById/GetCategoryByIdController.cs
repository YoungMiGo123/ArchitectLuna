using CatalogService.Common.Results;
using CatalogService.Features.Categories.GetCategoryById;
using CatalogService.Features.Categories.GetCategoryById.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Categories.GetCategoryById;

[ApiController]
public sealed class GetCategoryByIdController : ControllerBase
{
    [HttpGet("/api/categories/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetCategoryByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetCategoryByIdResult>>(new GetCategoryByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
