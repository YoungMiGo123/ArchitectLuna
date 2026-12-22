using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes;
using ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.GetAllAppointmentNotes;

public sealed class GetAllAppointmentNotesEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/appointments/appointment-notes", async ([AsParameters] GetAllAppointmentNotesQuery query, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(query, cancellationToken);
            return result.ToOkResponse(value => new ClinicBooking.Api.Responses.PagedResponse<GetAllAppointmentNotesResponse>(value.Items.Select(item => item.ToResponse()).ToList(), value.Page, value.PageSize, value.TotalCount));
        })

    .Produces<ApiResponse<ClinicBooking.Api.Responses.PagedResponse<GetAllAppointmentNotesResponse>>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
