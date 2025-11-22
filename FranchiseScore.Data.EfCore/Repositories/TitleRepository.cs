using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class TitleRepository(FranchiseDbContext dbContext) : IBaseRepository<TitleDto>
    {
        private readonly FranchiseDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));

        public async Task<TitleDto> GetOrCreateAsync(TitleDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new ArgumentException("Name must be provided", nameof(item));
            }

            TitleDto? result = null;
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

            var entity = new Tables.Title()
            {
                Name = item.Name,
                Score = item.Score,
            };

            await _dbContext.Titles.AddAsync(entity, cancellationToken);

            try
            {
                await _dbContext.SaveChangesAsync(true, cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                Debug.WriteLine(ex);
                throw;
            }

            return new TitleDto { Id = entity.TitleId, Name = entity.Name };
        }

        public async Task<int> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Titles.FirstOrDefaultAsync(x => x.TitleId == id, cancellationToken);

            if (entity == null)
            {
                return 0;
            }

            _dbContext.Titles.Remove(entity);
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<IEnumerable<TitleDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            return await _dbContext.Titles.AsNoTracking()
                .Select(x => new TitleDto { Id = x.TitleId, Name = x.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<TitleDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Titles
                .AsNoTracking().FirstOrDefaultAsync(x => x.TitleId == id, cancellationToken);

            return entity is null ? null : new TitleDto { Id = entity.TitleId, Name = entity.Name };
        }

        public async Task<TitleDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Titles
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new TitleDto { Id = entity.TitleId, Name = entity.Name };
        }
    }
}
