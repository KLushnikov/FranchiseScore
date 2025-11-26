using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class SourceRepository(FranchiseDbContext dbContext) : IBaseRepository<IdNameDto>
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

            var entity = new Tables.Source()
            {
                Name = item.Name,
            };

            await _dbContext.Sources.AddAsync(entity, cancellationToken);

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
                Id = entity.SourceId,
                Name = item.Name
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Sources.FirstOrDefaultAsync(x => x.SourceId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Sources.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Sources.AsNoTracking()
                .Select(x => new IdNameDto
                {
                    Id = x.SourceId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Sources.AsNoTracking().Where(x => x.SourceId == id)
                .Select(x => new IdNameDto
                {
                    Id = x.SourceId,
                    Name = x.Name
                })
                .FirstOrDefaultAsync(cancellationToken);

            return entity;
        }

        public async Task<IEnumerable<IdNameDto>> GetValuesByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
            {
                return [];
            }

            var entities = await _dbContext.Sources.AsNoTracking()
                .Where(x => ids.Contains(x.SourceId))
                .Select(x => new IdNameDto
                {
                    Id = x.SourceId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);

            return entities;
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Sources
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.SourceId, Name = entity.Name };
        }

        public async Task UpdateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var source = await _dbContext.Sources.FirstOrDefaultAsync(x => x.SourceId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            source.Name = item.Name;

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<IdNameDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var sources = await _dbContext.Sources
                .Where(x => ids.Contains(x.SourceId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(sources.Select(d => d.SourceId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var source in sources)
            {
                source.Name = itemDictionary[source.SourceId].Name;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
