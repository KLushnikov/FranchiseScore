using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace FranchiseScore.Math
{
    public class BayesianAdjustment(ITitleRepository titleRepository,
        [FromKeyedServices("franchise")] IBaseRepository<FranchiseDto> franchiseRepository)
    {
        private readonly ITitleRepository _titleRepository = titleRepository;
        private readonly IBaseRepository<FranchiseDto> _franchiseRepository = franchiseRepository;

        public async Task UpdateFranchiseScoreBayesianAdjustment(CancellationToken cancellationToken = default)
        {
            // Bayesian shrinkage formula implementation.
            // Theory: see docs/bayesian_shrinkage_theory.md
            // Formula: R̃ = (v/(v+m)) * R + (m/(v+m)) * C

            decimal C = await _titleRepository.GetGlobalAverageRatingAsync(cancellationToken);
            decimal m = await _titleRepository.GetMedianScoredUsersAsync(cancellationToken);

            var franchises = await _franchiseRepository.GetAllAsync(cancellationToken);

            foreach (var franchise in franchises)
            {
                franchise.Titles = [.. await _titleRepository.GetTitleDtosByFranchiseDtoAsync(franchise, cancellationToken)];

                List<(decimal, decimal)> Rs = [];
                foreach (var title in franchise.Titles)
                {
                    decimal Ri = title.Score;
                    decimal vi = title.ScoredUsersCount;
                    decimal adjusted = (vi / (m + vi)) * Ri + (m / (vi + m)) * C;

                    Rs.Add((adjusted, vi));
                }

                decimal totalWeight = Rs.Sum(x => x.Item2);
                decimal weightedSum = Rs.Sum(x => x.Item1 * x.Item2);

                decimal Rf = totalWeight == 0 ? 0 : weightedSum / totalWeight;

                franchise.Score = Rf;
                await _franchiseRepository.UpdateAsync(franchise, cancellationToken);
            }
        }
    }
}
