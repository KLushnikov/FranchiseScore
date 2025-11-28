using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class GenreRepository(FranchiseDbContext dbContext) : IBaseRepository<IdNameDto>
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

            var entity = new Tables.Genre()
            {
                Name = item.Name,
            };

            await _dbContext.Genres.AddAsync(entity, cancellationToken);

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
                Id = entity.GenreId,
                Name = item.Name
            };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Genres.FirstOrDefaultAsync(x => x.GenreId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Genres.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<IdNameDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Genres.AsNoTracking()
                .Select(x => new IdNameDto
                {
                    Id = x.GenreId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Genres.AsNoTracking().Where(x => x.GenreId == id)
                .Select(x => new IdNameDto
                {
                    Id = x.GenreId,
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

            return await _dbContext.Genres.AsNoTracking()
                .Where(x => ids.Contains(x.GenreId))
                .Select(x => new IdNameDto
                {
                    Id = x.GenreId,
                    Name = x.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Genres
                .AsNoTracking().Where(x => x.Name == name)
                .Select(x => new IdNameDto
                {
                    Id = x.GenreId,
                    Name = x.Name
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task UpdateAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var genre = await _dbContext.Genres.FirstOrDefaultAsync(x => x.GenreId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            genre.Name = item.Name;

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<IdNameDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var genres = await _dbContext.Genres
                .Where(x => ids.Contains(x.GenreId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(genres.Select(d => d.GenreId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var genre in genres)
            {
                genre.Name = itemDictionary[genre.GenreId].Name;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
