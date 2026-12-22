using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.ListPatientAppointments;
using ClinicBooking.Application.Features.Appointments.ListPatientAppointments.Contracts;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.ListPatientAppointments;

public sealed class ListPatientAppointmentsEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapGet("/api/appointments/list-patient-appointments/{patientId}", async (Guid patientId, ISender sender, CancellationToken cancellationToken) =>
        {
            var result = await sender.Send(new ListPatientAppointmentsQuery(patientId), cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })

    .Produces<ApiResponse<ListPatientAppointmentsResponse>>(StatusCodes.Status200OK)
    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
