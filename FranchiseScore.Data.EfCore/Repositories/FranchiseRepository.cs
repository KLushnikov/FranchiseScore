using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class FranchiseRepository(FranchiseDbContext dbContext) : IFranchiseRepository
    {
        private readonly FranchiseDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

        public async Task<FranchiseDto> GetOrCreateAsync(FranchiseDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new ArgumentException("Name must be provided", nameof(item));
            }

            FranchiseDto? result = null;
            if (item.Id != default)
            {
                result = await GetValueByIdAsync(item.Id, cancellationToken);
                if (result is not null)
                {
                    return result;
                }
            }

            result ??= await GetValueByNameAsync(item.Name, cancellationToken);
            if (result is not null)
            {
                return result;
            }

            var entity = new Tables.Franchise()
            {
                Name = item.Name,
                Score = item.Score,
            };

            await _dbContext.Franchises.AddAsync(entity, cancellationToken);

            try
            {
                await _dbContext.SaveChangesAsync(true, cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                Debug.WriteLine(ex);
                throw;
            }

            return new FranchiseDto
            {
                Id = entity.FranchiseId,
                Name = item.Name,
                Score = item.Score,
                Titles = item.Titles
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Franchises.FirstOrDefaultAsync(x => x.FranchiseId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Franchises.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<FranchiseDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var franchises = await _dbContext.Franchises
                .AsNoTracking().ToListAsync(cancellationToken);

            var result = new List<FranchiseDto>();

            foreach (var franchise in franchises)
            {
                result.Add(new FranchiseDto
                {
                    Id = franchise.FranchiseId,
                    Name = franchise.Name,
                    Score = franchise.Score,
                });
            }

            return result;
        }

        public async Task<FranchiseDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Franchises.AsNoTracking().Where(x => x.FranchiseId == id)
                .Select(x => new FranchiseDto
                {
                    Id = x.FranchiseId,
                    Name = x.Name,
                    Score = x.Score
                })
                .FirstOrDefaultAsync(cancellationToken);

        }

        public async Task<IEnumerable<FranchiseDto>> GetValuesByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
            {
                return [];
            }

            return await _dbContext.Franchises.AsNoTracking()
                .Where(x => ids.Contains(x.FranchiseId))
                .Select(x => new FranchiseDto
                {
                    Id = x.FranchiseId,
                    Name = x.Name,
                    Score = x.Score
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<FranchiseDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Franchises
                .AsNoTracking().Where(x => x.Name == name)
                .Select(x => new FranchiseDto
                {
                    Id = x.FranchiseId,
                    Name = x.Name,
                    Score = x.Score
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task UpdateAsync(FranchiseDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var franchise = await _dbContext.Franchises.FirstOrDefaultAsync(x => x.FranchiseId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            franchise.Name = item.Name;
            franchise.Score = item.Score;

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<FranchiseDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var franchises = await _dbContext.Franchises
                .Where(x => ids.Contains(x.FranchiseId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(franchises.Select(d => d.FranchiseId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var franchise in franchises)
            {
                var item = itemDictionary[franchise.FranchiseId];
                franchise.Name = item.Name;
                franchise.Score = item.Score;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<int?> GetLastAsync(CancellationToken cancellationToken = default)
        {
            if (!_dbContext.Franchises.Any())
            {
                return null;
            }

            return await _dbContext.Franchises.MaxAsync(x => x.FranchiseId, cancellationToken);
        }
    }
}
