namespace AutoWorkshop.Application.Persistence;

/// <summary>
/// Opens a short-lived IAutoWorkshopDbContext that carries the current request's user and
/// correlation id. Handlers take this, never a context: open one with <c>await using</c>, use it, let it go.
/// </summary>
public interface IAutoWorkshopDbContextFactory
{
    Task<IAutoWorkshopDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default);
}
