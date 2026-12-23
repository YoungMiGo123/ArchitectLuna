using System.Text.Json.Serialization;

namespace AutoWorkshop.Domain.Enums;

/// <summary>
/// The values of Customer.PreferredContact, sent and stored as text. They start at 1, so that a value
/// someone left out (0) is an error instead of the first one.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<CustomerPreferredContact>))]
public enum CustomerPreferredContact
{
    Email = 1,
    Phone,
    WhatsApp,
}
