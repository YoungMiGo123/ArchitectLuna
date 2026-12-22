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


            .ProducesProblem(StatusCodes.Status400BadRequest)

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
