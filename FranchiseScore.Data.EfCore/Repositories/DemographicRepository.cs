using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class DemographicRepository(FranchiseDbContext dbContext) : IBaseRepository<IdNameDto>
    {
        private readonly FranchiseDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

        public async Task<IdNameDto> GetOrCreateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new ArgumentException("Name must be provided", nameof(item));
            }

            IdNameDto? result = null;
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

            var entity = new Tables.Demographic()
            {
                Name = item.Name,
            };

            await _dbContext.Demographics.AddAsync(entity, cancellationToken);

            try
            {
                await _dbContext.SaveChangesAsync(true, cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                Debug.WriteLine(ex);
                throw;
            }

            return new IdNameDto
            {
                Id = entity.DemographicId,
                Name = item.Name
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Demographics.FirstOrDefaultAsync(x => x.DemographicId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Demographics.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Demographics.AsNoTracking()
                .Select(x => new IdNameDto
                {
                    Id = x.DemographicId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Demographics.AsNoTracking().Where(x => x.DemographicId == id)
                .Select(x => new IdNameDto
                {
                    Id = x.DemographicId,
                    Name = x.Name
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetValuesByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
            {
                return [];
            }

            return await _dbContext.Demographics.AsNoTracking()
                .Where(x => ids.Contains(x.DemographicId))
                .Select(x => new IdNameDto
                {
                    Id = x.DemographicId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Demographics
                .AsNoTracking().Where(x => x.Name == name)
                .Select(x => new IdNameDto
                {
                    Id = x.DemographicId,
                    Name = x.Name
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task UpdateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var demographic = await _dbContext.Demographics.FirstOrDefaultAsync(x => x.DemographicId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            demographic.Name = item.Name;
            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<IdNameDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last().Name);

            var ids = itemDictionary.Keys.ToList();

            var demographics = await _dbContext.Demographics
                .Where(x => ids.Contains(x.DemographicId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(demographics.Select(d => d.DemographicId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var demographic in demographics)
            {
                demographic.Name = itemDictionary[demographic.DemographicId];
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
