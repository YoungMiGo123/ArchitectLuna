using System.Collections.Concurrent;
using ApprovalsService.Application.Persistence;

namespace ApprovalsService.Infrastructure;

/// <summary>
/// Process-lifetime store backing the "in-memory" persistence provider. One dictionary
/// keyed by (entity type, id) covers every entity — no per-entity registration needed in
/// startup code. Registered as a singleton, so data survives across requests but not
/// across an app restart.
/// </summary>
public sealed class InMemoryStore : IInMemoryStore
{
    private readonly ConcurrentDictionary<(Type EntityType, Guid Id), object> items = new();

    public void Save<T>(Guid id, T entity) where T : notnull =>
        items[(typeof(T), id)] = entity;

    public T? Find<T>(Guid id) where T : class =>
        items.TryGetValue((typeof(T), id), out var value) ? (T)value : null;

    public void Remove<T>(Guid id) =>
        items.TryRemove((typeof(T), id), out _);

    public IReadOnlyList<T> GetAll<T>() =>
        items.Where(kv => kv.Key.EntityType == typeof(T)).Select(kv => (T)kv.Value).ToList();
}
