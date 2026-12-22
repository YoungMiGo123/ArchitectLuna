using CatalogService.Common.Results;
using CatalogService.Features.Products.GetAllProducts;
using CatalogService.Features.Products.GetAllProducts.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.GetAllProducts;

[ApiController]
public sealed class GetAllProductsController : ControllerBase
{
    [HttpGet("/api/products")]
    [ProducesResponseType(typeof(ApiResponse<CatalogService.Responses.PagedResponse<GetAllProductsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllProductsQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<PagedResult<GetAllProductsResult>>>(query, cancellationToken);
        return result.ToOkActionResponse(value => new CatalogService.Responses.PagedResponse<GetAllProductsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
