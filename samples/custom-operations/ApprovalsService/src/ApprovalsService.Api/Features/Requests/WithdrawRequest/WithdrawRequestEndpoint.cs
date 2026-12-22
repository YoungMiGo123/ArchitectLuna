using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.WithdrawRequest;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.WithdrawRequest;

public sealed class WithdrawRequestEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapDelete("/api/requests/{id}/withdraw-request", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new WithdrawRequestCommand(id), cancellationToken);
            return result.ToNoContentResponse();
        })


            .Produces(StatusCodes.Status204NoContent)


            .ProducesProblem(StatusCodes.Status400BadRequest)

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
