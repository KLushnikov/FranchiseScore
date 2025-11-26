using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class ThemeRepository(FranchiseDbContext dbContext) : IBaseRepository<IdNameDto>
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

            var entity = new Tables.Theme()
            {
                Name = item.Name,
            };

            await _dbContext.Themes.AddAsync(entity, cancellationToken);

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
                Id = entity.ThemeId,
                Name = entity.Name
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Themes.FirstOrDefaultAsync(x => x.ThemeId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Themes.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Themes.AsNoTracking()
                .Select(x => new IdNameDto
                {
                    Id = x.ThemeId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Themes.AsNoTracking().Where(x => x.ThemeId == id)
                .Select(x => new IdNameDto
                {
                    Id = x.ThemeId,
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

            var entities = await _dbContext.Themes.AsNoTracking()
                .Where(x => ids.Contains(x.ThemeId))
                .Select(x => new IdNameDto
                {
                    Id = x.ThemeId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);

            return entities;
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Themes
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.ThemeId, Name = entity.Name };
        }

        public async Task UpdateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var theme = await _dbContext.Themes.FirstOrDefaultAsync(x => x.ThemeId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            theme.Name = item.Name;

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<IdNameDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var themes = await _dbContext.Themes
                .Where(x => ids.Contains(x.ThemeId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(themes.Select(d => d.ThemeId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var theme in themes)
            {
                theme.Name = itemDictionary[theme.ThemeId].Name;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

    }
}
