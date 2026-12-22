using CatalogService.Common.Results;
using CatalogService.Features.Products.GetProductById;
using CatalogService.Features.Products.GetProductById.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.GetProductById;

[ApiController]
public sealed class GetProductByIdController : ControllerBase
{
    [HttpGet("/api/products/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetProductByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<GetProductByIdResult>>(new GetProductByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
