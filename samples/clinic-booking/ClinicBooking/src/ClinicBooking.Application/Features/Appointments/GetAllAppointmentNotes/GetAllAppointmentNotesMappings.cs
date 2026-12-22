
using ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes.Contracts;


namespace ClinicBooking.Application.Features.Appointments.GetAllAppointmentNotes;

public static class GetAllAppointmentNotesMappings
{


    public static GetAllAppointmentNotesResponse ToResponse(this GetAllAppointmentNotesResult result) =>
        new(result.Id, result.AppointmentId, result.AuthorId, result.Text);

}
