using SupportDesk.Persistence.Common;

namespace SupportDesk.Persistence.Documents;

public sealed class Agent : BaseEntity
{
    public string DisplayName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public bool IsOnline { get; set; }
}
