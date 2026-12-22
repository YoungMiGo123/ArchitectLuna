using BillingService.Api.Common;
using BillingService.Api.Responses;
using BillingService.Api.Results;
using BillingService.Application.Common.Results;
using BillingService.Application.Features.Invoices.CreateLineItem;
using BillingService.Application.Features.Invoices.CreateLineItem.Contracts;
using FluentValidation;
using Mediator;


namespace BillingService.Api.Features.Invoices.CreateLineItem;

public sealed class CreateLineItemEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/invoices/line-items", async (CreateLineItemRequest request, IValidator<CreateLineItemCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/invoices/line-items/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateLineItemResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
