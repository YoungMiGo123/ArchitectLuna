using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.RejectRequest;
using ApprovalsService.Application.Features.Requests.RejectRequest.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.RejectRequest;

public sealed class RejectRequestEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/requests/{id}/reject", async (Guid id, RejectRequestRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<RejectRequestResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
