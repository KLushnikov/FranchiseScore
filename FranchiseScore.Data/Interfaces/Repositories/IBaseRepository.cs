namespace FranchiseScore.Data.Interfaces.Repositories
{
    public interface IBaseRepository<T> where T : class
    {
        Task<T> CreateOrEditAsync(T item, CancellationToken cancellationToken = default);
        Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default);
        Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
        Task<T?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<T?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default);
    }
}
