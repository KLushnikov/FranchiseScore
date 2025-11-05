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

        public async Task<IdNameDto> CreateOrEditAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new ArgumentException("Name must be provided", nameof(item));
            }

            Tables.Source entity;
            if (await _dbContext.Sources.AnyAsync(x => x.SourceId == item.Id, cancellationToken))
            {
                entity = await _dbContext.Sources.FirstAsync(x => x.SourceId == item.Id, cancellationToken);
                entity.Name = item.Name;
                await _dbContext.SaveChangesAsync(cancellationToken);
                return item;
            }

            entity = new()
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

            return new IdNameDto { Id = entity.SourceId, Name = entity.Name };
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
                .Select(x => new IdNameDto { Id = x.SourceId, Name = x.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Sources
                .AsNoTracking().FirstOrDefaultAsync(x => x.SourceId == id, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.SourceId, Name = entity.Name };
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Sources
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.SourceId, Name = entity.Name };
        }
    }
}
