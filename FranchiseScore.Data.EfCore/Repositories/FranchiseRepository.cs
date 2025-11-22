using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class FranchiseRepository(FranchiseDbContext dbContext) : IBaseRepository<FranchiseDto>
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

            return new FranchiseDto { Id = entity.FranchiseId, Name = entity.Name };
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
            return await _dbContext.Franchises.AsNoTracking()
                .Select(x => new FranchiseDto { Id = x.FranchiseId, Name = x.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<FranchiseDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Franchises
                .AsNoTracking().FirstOrDefaultAsync(x => x.FranchiseId == id, cancellationToken);

            return entity is null ? null : new FranchiseDto { Id = entity.FranchiseId, Name = entity.Name };
        }

        public async Task<FranchiseDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Franchises
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new FranchiseDto { Id = entity.FranchiseId, Name = entity.Name };
        }
    }
}
