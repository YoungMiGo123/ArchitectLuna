using ApprovalsService.Api.Common;
using ApprovalsService.Api.Responses;
using ApprovalsService.Api.Results;
using ApprovalsService.Application.Common.Results;
using ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport;
using ApprovalsService.Application.Features.Reports.ScheduleMonthlyReport.Contracts;
using FluentValidation;
using Mediator;


namespace ApprovalsService.Api.Features.Reports.ScheduleMonthlyReport;

public sealed class ScheduleMonthlyReportEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPost("/api/reports", async (ScheduleMonthlyReportRequest request, IValidator<ScheduleMonthlyReportCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand();
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToCreatedResponse(value => $"/api/reports/{value.Id}", value => value.ToResponse());
        })


            .Produces<ApiResponse<ScheduleMonthlyReportResponse>>(StatusCodes.Status201Created)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
