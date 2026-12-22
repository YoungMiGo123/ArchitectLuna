using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById;
using ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.GetAppointmentNoteById;

public sealed class GetAppointmentNoteByIdEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/appointments/appointment-notes/{id}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new GetAppointmentNoteByIdQuery(id), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<GetAppointmentNoteByIdResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
