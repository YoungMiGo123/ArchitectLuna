using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Catalog.DeleteProduct;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Catalog.DeleteProduct;

[ApiController]
public sealed class DeleteProductController : ControllerBase
{
    [HttpDelete("/api/catalog/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteProductCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
