using ClinicBooking.Api.Common;
using ClinicBooking.Api.Responses;
using ClinicBooking.Api.Results;
using ClinicBooking.Application.Common.Results;
using ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote;
using ClinicBooking.Application.Features.Appointments.UpdateAppointmentNote.Contracts;
using FluentValidation;
using Mediator;


namespace ClinicBooking.Api.Features.Appointments.UpdateAppointmentNote;

public sealed class UpdateAppointmentNoteEndpoint : IEndpointDefinition
{
    public void Map(IEndpointRouteBuilder app)
    {

        app.MapPut("/api/appointments/appointment-notes/{id}", async (Guid id, UpdateAppointmentNoteRequest request, IValidator<UpdateAppointmentNoteCommand> validator, ISender sender, CancellationToken cancellationToken) =>
        {
            var command = request.ToCommand(id);
            var validationResult = await validator.ValidateAsync(command, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationErrorResponse();
            }

            var result = await sender.Send(command, cancellationToken);
            return result.ToOkResponse(value => value.ToResponse());
        })


            .Produces<ApiResponse<UpdateAppointmentNoteResponse>>(StatusCodes.Status200OK)

    .Produces<ApiResponse<object>>(StatusCodes.Status400BadRequest)
    .Produces<ApiResponse<object>>(StatusCodes.Status404NotFound)
    .Produces<ApiResponse<object>>(StatusCodes.Status409Conflict)
    .Produces<ApiResponse<object>>(StatusCodes.Status500InternalServerError);
    }
}
