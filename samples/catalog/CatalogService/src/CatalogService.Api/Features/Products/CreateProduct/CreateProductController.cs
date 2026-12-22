using CatalogService.Common.Results;
using CatalogService.Features.Products.CreateProduct;
using CatalogService.Features.Products.CreateProduct.Contracts;
using CatalogService.Responses;
using CatalogService.Results;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Wolverine;


namespace CatalogService.Features.Products.CreateProduct;

[ApiController]
public sealed class CreateProductController : ControllerBase
{
    [HttpPost("/api/products")]

    [ProducesResponseType(typeof(ApiResponse<CreateProductResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateProductRequest request, IValidator<CreateProductCommand> validator, IMessageBus bus, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await bus.InvokeAsync<Result<CreateProductResult>>(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/products/{value.Id}", value => value.ToResponse());
    }

}
