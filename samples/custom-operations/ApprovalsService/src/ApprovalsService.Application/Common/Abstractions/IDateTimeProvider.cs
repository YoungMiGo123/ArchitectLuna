namespace ApprovalsService.Application.Common.Abstractions;

/// <summary>Injectable clock so application code never calls DateTime.UtcNow directly (testability).</summary>
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
