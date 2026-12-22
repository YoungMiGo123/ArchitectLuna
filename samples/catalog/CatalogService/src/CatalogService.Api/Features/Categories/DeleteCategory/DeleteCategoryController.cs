using CatalogService.Common.Results;
using CatalogService.Features.Categories.DeleteCategory;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Categories.DeleteCategory;

[ApiController]
public sealed class DeleteCategoryController : ControllerBase
{
    [HttpDelete("/api/categories/{id}")]

    [ProducesResponseType(StatusCodes.Status204NoContent)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, IMessageBus bus, CancellationToken cancellationToken)
    {
        var result = await bus.InvokeAsync<Result<DeleteCategoryResult>>(new DeleteCategoryCommand(id), cancellationToken);
        return result.ToNoContentActionResponse();
    }

}
