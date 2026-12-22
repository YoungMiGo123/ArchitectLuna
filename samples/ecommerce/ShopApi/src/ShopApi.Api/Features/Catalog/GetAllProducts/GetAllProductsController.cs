using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Catalog.GetAllProducts;
using ShopApi.Features.Catalog.GetAllProducts.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Catalog.GetAllProducts;

[ApiController]
public sealed class GetAllProductsController : ControllerBase
{
    [HttpGet("/api/catalog")]
    [ProducesResponseType(typeof(ApiResponse<ShopApi.Responses.PagedResponse<GetAllProductsResponse>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] GetAllProductsQuery query, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.ToOkActionResponse(value => new ShopApi.Responses.PagedResponse<GetAllProductsResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
    }

}
