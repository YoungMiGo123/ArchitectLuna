using CatalogService.Common.Results;
using CatalogService.Features.Products.DeleteProduct;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.DeleteProduct;

[ApiController]
public sealed class DeleteProductController : ControllerBase
{
    [HttpDelete("/api/products/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteProductResult>>(new DeleteProductCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
