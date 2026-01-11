using FranchiseScore.Core.Dtos;

namespace FranchiseScore.Data.Interfaces.Repositories
{
    public interface IFranchiseRepository : IBaseRepository<FranchiseDto>
    {
        Task<int?> GetLastAsync(CancellationToken cancellationToken = default);
    }
}
