namespace InventoryService.Application.Common.Abstractions;

/// <summary>
/// Who is performing the current action. Application code depends on this abstraction —
/// never on HttpContext directly; the API layer provides the HTTP-backed implementation.
/// </summary>
public interface IUserContext
{
    string? UserId { get; }

    string? Email { get; }

    IReadOnlyList<string> Roles { get; }

    string? CorrelationId { get; }
}
