using FluentValidation;
using Mediator;
using PricingGateway.Common;
using PricingGateway.Common.Results;
using PricingGateway.Features.Quotes.DeleteQuote;
using PricingGateway.Responses;
using PricingGateway.Results;


namespace PricingGateway.Features.Quotes.DeleteQuote;

public sealed class DeleteQuoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/quotes/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new DeleteQuoteCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
