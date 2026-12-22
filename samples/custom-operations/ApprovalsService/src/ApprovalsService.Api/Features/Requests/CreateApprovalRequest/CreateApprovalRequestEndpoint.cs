using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.CreateApprovalRequest;
using ApprovalsService.Application.Features.Requests.CreateApprovalRequest.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.CreateApprovalRequest;

public sealed class CreateApprovalRequestEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/requests", async (CreateApprovalRequestRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/requests/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<CreateApprovalRequestResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
