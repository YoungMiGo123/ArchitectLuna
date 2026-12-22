namespace MembershipService.Persistence.Common;

/// <summary>
/// Common production fields shared by every generated entity. Audit fields are declared
/// here so persistence and application code have one consistent shape; populating them is
/// business logic and belongs in handlers/interceptors.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }
}
