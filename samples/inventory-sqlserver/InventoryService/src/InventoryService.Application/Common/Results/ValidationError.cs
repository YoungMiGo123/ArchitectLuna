namespace InventoryService.Application.Common.Results;

/// <summary>A validation failure carrying the per-field messages, for handler-level validation outcomes.</summary>
public sealed record ValidationError : Error
{
    public ValidationError(IReadOnlyDictionary<string, string[]> failures)
        : base(ErrorType.Validation, "validation_failed", "One or more validation failures occurred.")
    {
        Failures = failures;
    }

    public IReadOnlyDictionary<string, string[]> Failures { get; }
}
