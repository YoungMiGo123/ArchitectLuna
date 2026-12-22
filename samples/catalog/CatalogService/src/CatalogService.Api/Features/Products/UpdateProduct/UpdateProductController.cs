using CatalogService.Common.Results;
using CatalogService.Features.Products.UpdateProduct;
using CatalogService.Features.Products.UpdateProduct.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.UpdateProduct;

[ApiController]
public sealed class UpdateProductController : ControllerBase
{
    [HttpPut("/api/products/{id}")]

    [ProducesResponseType(typeof(ApiResponse<UpdateProductResponse>), StatusCodes.Status200OK)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(Guid id, UpdateProductRequest request, IValidator<UpdateProductCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand(id);
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<UpdateProductResult>>(command, cancellationToken);
        return result.ToOkActionResponse(value => value.ToResponse());
    }

}
