using CatalogService.Common.Results;
using CatalogService.Features.Products.FindBySku;
using CatalogService.Features.Products.FindBySku.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.FindBySku;

[ApiController]
public sealed class FindBySkuController : ControllerBase
{
    [HttpGet("/api/products/find-by-sku")]
    [ProducesResponseType(typeof(ApiResponse<FindBySkuResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle([FromQuery] FindBySkuQuery query, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<FindBySkuResult>>(query, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
