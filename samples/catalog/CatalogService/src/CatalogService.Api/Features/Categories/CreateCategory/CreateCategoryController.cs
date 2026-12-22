using CatalogService.Common.Results;
using CatalogService.Features.Categories.CreateCategory;
using CatalogService.Features.Categories.CreateCategory.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Categories.CreateCategory;

[ApiController]
public sealed class CreateCategoryController : ControllerBase
{
    [HttpPost("/api/categories")]

    [ProducesResponseType(typeof(ApiResponse<CreateCategoryResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateCategoryRequest request, IValidator<CreateCategoryCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreateCategoryResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/categories/{value.Id}", value => value.ToResponse());
    }

}
