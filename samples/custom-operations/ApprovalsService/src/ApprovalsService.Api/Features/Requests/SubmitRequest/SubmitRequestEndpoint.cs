using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Requests.SubmitRequest;
using ApprovalsService.Application.Features.Requests.SubmitRequest.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Requests.SubmitRequest;

public sealed class SubmitRequestEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/requests/submit-request", async (SubmitRequestRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/requests/submit-request/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<SubmitRequestResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
