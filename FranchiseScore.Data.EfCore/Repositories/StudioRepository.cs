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

        public async Task<IdNameDto> CreateOrEditAsync(IdNameDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);

            if (string.IsNullOrWhiteSpace(item.Name))
            {
                throw new ArgumentException("Name must be provided", nameof(item));
            }

            Tables.Studio entity;
            if (await _dbContext.Studios.AnyAsync(x => x.StudioId == item.Id, cancellationToken))
            {
                entity = await _dbContext.Studios.FirstAsync(x => x.StudioId == item.Id, cancellationToken);
                entity.Name = item.Name;
                await _dbContext.SaveChangesAsync(cancellationToken);
                return item;
            }

            entity = new()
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

            return new IdNameDto { Id = entity.StudioId, Name = entity.Name };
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
                .Select(x => new IdNameDto { Id = x.StudioId, Name = x.Name })
                .ToListAsync(cancellationToken);
        }

        public async Task<IdNameDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Studios
                .AsNoTracking().FirstOrDefaultAsync(x => x.StudioId == id, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.StudioId, Name = entity.Name };
        }

        public async Task<IdNameDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Studios
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new IdNameDto { Id = entity.StudioId, Name = entity.Name };
        }
    }
}
