using FranchiseScore.Core.Dtos;

namespace FranchiseScore.Data.Interfaces.Repositories
{
    public interface ITitleRepository : IBaseRepository<TitleDto>
    {
        Task<bool> IsUrlExistsAsync(string url, CancellationToken cancellationToken = default);
        Task<decimal> GetGlobalAverageRatingAsync(CancellationToken cancellationToken = default);
        Task<int> GetMedianScoredUsersAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<TitleDto>> GetTitleDtosByFranchiseDtoAsync(FranchiseDto franchise, CancellationToken cancellationToken = default);
        Task<int> DeleteByFranchiseIdAsync(int franchiseId, CancellationToken cancellationToken = default);
    }
}
