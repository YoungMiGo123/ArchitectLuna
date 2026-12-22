
using ClinicBooking.Application.Features.Appointments.FindAvailableSlots.Contracts;


namespace ClinicBooking.Application.Features.Appointments.FindAvailableSlots;

public static class FindAvailableSlotsMappings
{


    public static FindAvailableSlotsResponse ToResponse(this FindAvailableSlotsResult result) =>
        new(result.PractitionerId, result.Date);

}
