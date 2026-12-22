using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.UpdateApprovalRequest;
using ApprovalsService.Application.Features.Requests.UpdateApprovalRequest.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.UpdateApprovalRequest;

public sealed class UpdateApprovalRequestEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/requests/{id}", async (Guid id, UpdateApprovalRequestRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateApprovalRequestResponse>>(StatusCodes.Status200OK)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
