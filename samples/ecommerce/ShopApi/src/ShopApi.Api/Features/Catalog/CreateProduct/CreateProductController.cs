using FluentValidation;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Common.Results;
using ShopApi.Features.Catalog.CreateProduct;
using ShopApi.Features.Catalog.CreateProduct.Contracts;
using ShopApi.Responses;
using ShopApi.Results;


namespace ShopApi.Features.Catalog.CreateProduct;

[ApiController]
public sealed class CreateProductController : ControllerBase
{
    [HttpPost("/api/catalog")]

    [ProducesResponseType(typeof(ApiResponse<CreateProductResponse>), StatusCodes.Status201Created)]

    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]

    public async Task<IActionResult> Handle(CreateProductRequest request, IValidator<CreateProductCommand> validator, ISender sender, CancellationToken cancellationToken)
    {
        var command = request.ToCommand();
        var validationResult = await validator.ValidateAsync(command, cancellationToken);
        if (!validationResult.IsValid)
        {
            return validationResult.ToValidationActionErrorResponse();
        }

        var result = await sender.Send(command, cancellationToken);
        return result.ToCreatedActionResponse(value => $"/api/catalog/{value.Id}", value => value.ToResponse());
    }

}
