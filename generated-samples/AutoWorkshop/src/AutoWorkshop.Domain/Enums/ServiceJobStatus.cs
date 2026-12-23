using System.Text.Json.Serialization;

namespace AutoWorkshop.Domain.Enums;

/// <summary>
/// The values of ServiceJob.Status, sent and stored as text. They start at 1, so that a value
/// someone left out (0) is an error instead of the first one.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<ServiceJobStatus>))]
public enum ServiceJobStatus
{
    Booked = 1,
    InProgress,
    Completed,
    Cancelled,
}
