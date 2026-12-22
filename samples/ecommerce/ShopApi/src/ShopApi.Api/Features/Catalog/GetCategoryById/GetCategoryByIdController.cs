using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Catalog.GetCategoryById;
using ShopApi.Features.Catalog.GetCategoryById.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Catalog.GetCategoryById;

[ApiController]
public sealed class GetCategoryByIdController : ControllerBase
{
    [HttpGet("/api/catalog/categories/{id}")]
    [ProducesResponseType(typeof(ApiResponse<GetCategoryByIdResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCategoryByIdQuery(id), cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
