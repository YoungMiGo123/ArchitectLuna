using Mediator;
using PricingGateway.Common;
using PricingGateway.Common.Results;
using PricingGateway.Features.Quotes.GetQuoteById;
using PricingGateway.Features.Quotes.GetQuoteById.Contracts;
using PricingGateway.Responses;
using PricingGateway.Results;


namespace PricingGateway.Features.Quotes.GetQuoteById;

public sealed class GetQuoteByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/quotes/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetQuoteByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetQuoteByIdResponse>>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status400BadRequest)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
