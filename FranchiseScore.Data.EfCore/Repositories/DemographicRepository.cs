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

            return new IdNameDto { Id = entity.DemographicId, Name = entity.Name };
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
                .Select(x => new IdNameDto { Id = x.DemographicId, Name = x.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Demographics
                .AsNoTracking().FirstOrDefaultAsync(x => x.DemographicId == id, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.DemographicId, Name = entity.Name };
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Demographics
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.DemographicId, Name = entity.Name };
        }
    }
}
