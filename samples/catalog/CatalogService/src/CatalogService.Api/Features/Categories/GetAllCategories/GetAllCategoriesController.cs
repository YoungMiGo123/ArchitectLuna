using CatalogService.Common.Results;
using CatalogService.Features.Categories.GetAllCategories;
using CatalogService.Features.Categories.GetAllCategories.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Categories.GetAllCategories;

[ApiController]
public sealed class GetAllCategoriesController : ControllerBase
{
    [HttpGet("/api/categories")]
    [ProducesResponseType(typeof(ApiResponse<CatalogService.Responses.PagedResponse<GetAllCategoriesResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllCategoriesQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllCategoriesResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new CatalogService.Responses.PagedResponse<GetAllCategoriesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
