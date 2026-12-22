namespace ApprovalsService.Application.Persistence;

public interface IInMemoryStore
{
    void Save<T>(Guid id, T entity) where T : notnull;

    T? Find<T>(Guid id) where T : class;

    void Remove<T>(Guid id);

    IReadOnlyList<T> GetAll<T>();
}
