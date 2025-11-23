using FranchiseScore.Core.Dtos;

namespace FranchiseScore.Data.Interfaces.Repositories
{
    public interface ITitleRepository : IBaseRepository<TitleDto>
    {
        Task<bool> IsUrlExistsAsync(string url, CancellationToken cancellationToken = default);
    }
}
