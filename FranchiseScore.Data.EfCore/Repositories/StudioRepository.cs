using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class StudioRepository(FranchiseDbContext dbContext) : IBaseRepository<IdNameDto>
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

            var entity = new Tables.Studio()
            {
                Name = item.Name,
            };

            await _dbContext.Studios.AddAsync(entity, cancellationToken);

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
                Id = entity.StudioId,
                Name = item.Name
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Studios.FirstOrDefaultAsync(x => x.StudioId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Studios.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Studios.AsNoTracking()
                .Select(x => new IdNameDto
                {
                    Id = x.StudioId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Studios.AsNoTracking().Where(x => x.StudioId == id)
                .Select(x => new IdNameDto
                {
                    Id = x.StudioId,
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

            var entities = await _dbContext.Studios.AsNoTracking()
                .Where(x => ids.Contains(x.StudioId))
                .Select(x => new IdNameDto
                {
                    Id = x.StudioId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);

            return entities;
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Studios
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.StudioId, Name = entity.Name };
        }

        public async Task UpdateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var studio = await _dbContext.Studios.FirstOrDefaultAsync(x => x.StudioId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            studio.Name = item.Name;

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<IdNameDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var studios = await _dbContext.Studios
                .Where(x => ids.Contains(x.StudioId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(studios.Select(d => d.StudioId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var studio in studios)
            {
                studio.Name = itemDictionary[studio.StudioId].Name;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
