using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;
using ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport.Contracts;
using Mediator;


namespace ApprovalsService.Api.Features.Reports.ScheduleMonthlyReport;

public sealed class ScheduleMonthlyReportEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/reports", async (ScheduleMonthlyReportRequest request, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/reports/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<ScheduleMonthlyReportResponse>>(StatusCodes.Status201Created)


            .ProducesValidationProblem()

    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status500InternalServerError);
    }
}
