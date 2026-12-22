
using ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById.Contracts;


namespace ClinicBooking.Application.Features.Appointments.GetAppointmentNoteById;

public static class GetAppointmentNoteByIdMappings
{


    public static GetAppointmentNoteByIdResponse ToResponse(this GetAppointmentNoteByIdResult result) =>
        new(result.Id, result.AppointmentId, result.AuthorId, result.Text);

}
