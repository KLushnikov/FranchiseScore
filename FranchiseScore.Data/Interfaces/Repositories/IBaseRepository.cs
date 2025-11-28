namespace FranchiseScore.Data.Interfaces.Repositories
{
    public interface IBaseRepository<T> where T : class
    {
        Task<T> GetOrCreateAsync(T item, CancellationToken cancellationToken = default);
        Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default);
        Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<T?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<IEnumerable<T>> GetValuesByIdsAsync(IEnumerable<int> id, CancellationToken cancellationToken = default);
        Task<T?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default);
        Task UpdateAsync(T item, CancellationToken cancellationToken = default);
        Task UpdateRangeAsync(IEnumerable<T> items, CancellationToken cancellationToken = default);
    }
}
