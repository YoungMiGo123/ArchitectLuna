using Mediator;
using PricingGateway.Common;
using PricingGateway.Common.Results;
using PricingGateway.Features.Quotes.CreateQuote;
using PricingGateway.Features.Quotes.CreateQuote.Contracts;
using PricingGateway.Responses;
using PricingGateway.Results;


namespace PricingGateway.Features.Quotes.CreateQuote;

public sealed class CreateQuoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/quotes", async (CreateQuoteRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/quotes/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateQuoteResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
