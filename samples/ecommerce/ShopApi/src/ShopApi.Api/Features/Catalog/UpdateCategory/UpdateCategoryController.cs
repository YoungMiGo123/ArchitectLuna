using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Catalog.UpdateCategory;
using ShopApi.Features.Catalog.UpdateCategory.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Catalog.UpdateCategory;

[ApiController]
public sealed class UpdateCategoryController : ControllerBase
{
    [HttpPut("/api/catalog/categories/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdateCategoryResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdateCategoryRequest request, IValidator<UpdateCategoryCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
