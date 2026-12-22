using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.GetAppointmentById;
using ClinicBooking.Application.Features.Appointments.GetAppointmentById.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.GetAppointmentById;

public sealed class GetAppointmentByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/appointments/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAppointmentByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetAppointmentByIdResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
