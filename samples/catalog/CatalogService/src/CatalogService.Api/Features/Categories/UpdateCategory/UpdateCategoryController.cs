using CatalogService.Common.Results;
using CatalogService.Features.Categories.UpdateCategory;
using CatalogService.Features.Categories.UpdateCategory.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Categories.UpdateCategory;

[ApiController]
public sealed class UpdateCategoryController : ControllerBase
{
    [HttpPut("/api/categories/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdateCategoryResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdateCategoryRequest request, IValidator<UpdateCategoryCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<UpdateCategoryResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
