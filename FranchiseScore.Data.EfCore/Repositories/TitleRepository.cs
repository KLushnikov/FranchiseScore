using FranchiseScore.Core.Dtos;
using FranchiseScore.Data.EfCore.Contexts;
using FranchiseScore.Data.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Diagnostics;

namespace FranchiseScore.Data.EfCore.Repositories
{
    public class TitleRepository(FranchiseDbContext dbContext,
        [FromKeyedServices("demographic")] IBaseRepository<IdNameDto> demographicRepository,
        [FromKeyedServices("franchise")] IBaseRepository<FranchiseDto> franchiseRepository,
        [FromKeyedServices("genre")] IBaseRepository<IdNameDto> genreRepository,
        [FromKeyedServices("source")] IBaseRepository<IdNameDto> sourceRepository,
        [FromKeyedServices("studio")] IBaseRepository<IdNameDto> studioRepository,
        [FromKeyedServices("theme")] IBaseRepository<IdNameDto> themeRepository) : ITitleRepository
    {
        private readonly FranchiseDbContext _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        private readonly IBaseRepository<IdNameDto> _demographicRepository = demographicRepository ?? throw new ArgumentNullException(nameof(demographicRepository));
        private readonly IBaseRepository<FranchiseDto> _franchiseRepository = franchiseRepository ?? throw new ArgumentNullException(nameof(franchiseRepository));
        private readonly IBaseRepository<IdNameDto> _genreRepository = genreRepository ?? throw new ArgumentNullException(nameof(genreRepository));
        private readonly IBaseRepository<IdNameDto> _sourceRepository = sourceRepository ?? throw new ArgumentNullException(nameof(sourceRepository));
        private readonly IBaseRepository<IdNameDto> _studioRepository = studioRepository ?? throw new ArgumentNullException(nameof(studioRepository));
        private readonly IBaseRepository<IdNameDto> _themeRepository = themeRepository ?? throw new ArgumentNullException(nameof(themeRepository));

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

            var studiosId = item.Studios?.Select(s => s.Id).ToList() ?? [];

            var entity = new Tables.Title()
            {
                Name = item.Name,
                Url = item.Url,
                OriginalName = item.OriginalName,
                EnglishName = item.EnglishName,
                Score = item.Score,
                ScoredUsersCount = item.ScoredUsersCount,
                Type = item.Type,
                Episodes = item.Episodes,
                StartDate = item.StartDate,
                EndDate = item.EndDate,
                SourceId = item.Source?.Id,
                FranchiseId = item.Franchise?.Id,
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

            if (item.Studios is not null)
            {
                await _dbContext.TitleStudios.AddRangeAsync(
                        item.Studios.Select(x => new Tables.TitleStudio()
                        {
                            TitleId = entity.TitleId,
                            StudioId = x.Id
                        }), cancellationToken);
            }

            if (item.Genres is not null)
            {
                await _dbContext.TitleGenres.AddRangeAsync(
                        item.Genres.Select(x => new Tables.TitleGenre()
                        {
                            TitleId = entity.TitleId,
                            GenreId = x.Id
                        }), cancellationToken);
            }

            if (item.Themes is not null)
            {
                await _dbContext.TitleThemes.AddRangeAsync(
                        item.Themes.Select(x => new Tables.TitleTheme()
                        {
                            TitleId = entity.TitleId,
                            ThemeId = x.Id
                        }), cancellationToken);
            }

            if (item.Demographics is not null)
            {
                await _dbContext.TitleDemographics.AddRangeAsync(
                        item.Demographics.Select(x => new Tables.TitleDemographic()
                        {
                            TitleId = entity.TitleId,
                            DemographicId = x.Id
                        }), cancellationToken);
            }

            try
            {
                await _dbContext.SaveChangesAsync(true, cancellationToken);
            }
            catch (DbUpdateException ex)
            {
                Debug.WriteLine(ex);
                throw;
            }

            return new TitleDto
            {
                Id = entity.TitleId,
                Name = item.Name,
                Url = item.Url,
                OriginalName = item.OriginalName,
                EnglishName = item.EnglishName,
                Score = item.Score,
                ScoredUsersCount = item.ScoredUsersCount,
                Type = item.Type,
                Episodes = item.Episodes,
                StartDate = item.StartDate,
                EndDate = item.EndDate,
                Studios = item.Studios,
                Genres = item.Genres,
                Themes = item.Themes,
                Demographics = item.Demographics,
                Source = item.Source,
                Franchise = item.Franchise,
            };
        }

        public async Task<decimal> GetGlobalAverageRatingAsync(CancellationToken cancellationToken = default)
            => (await _dbContext.Titles.SumAsync(x => x.Score * x.ScoredUsersCount, cancellationToken))
                / (await _dbContext.Titles.SumAsync(x => x.ScoredUsersCount, cancellationToken));

        public async Task<int> GetMedianScoredUsersAsync(CancellationToken cancellationToken = default)
        {
            var count = await _dbContext.Titles.CountAsync(cancellationToken);

            if (count == 0)
            {
                return 0;
            }

            return await _dbContext.Titles.Select(x => x.ScoredUsersCount).OrderBy(x => x).Skip(count / 2).FirstAsync(cancellationToken);
        }

        public async Task<bool> IsUrlExistsAsync(string url, CancellationToken cancellationToken = default)
            => await _dbContext.Titles.AnyAsync(x => x.Url == url, cancellationToken);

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
                .Select(x => new TitleDto
                {
                    Id = x.TitleId,
                    Name = x.Name,
                    Url = x.Url,
                    OriginalName = x.OriginalName,
                    EnglishName = x.EnglishName,
                    Score = x.Score,
                    ScoredUsersCount = x.ScoredUsersCount,
                    Type = x.Type,
                    Episodes = x.Episodes,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    //Studios
                    //Genres
                    //Themes
                    //Demographics 
                    //Source 
                    //Franchise
                }).ToListAsync(cancellationToken);
        }

        public async Task<TitleDto?> GetValueByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Titles.AsNoTracking().Where(x => x.TitleId == id)
                .Select(x => new TitleDto
                {
                    Id = x.TitleId,
                    Name = x.Name,
                    Url = x.Url,
                    OriginalName = x.OriginalName,
                    EnglishName = x.EnglishName,
                    Score = x.Score,
                    ScoredUsersCount = x.ScoredUsersCount,
                    Type = x.Type,
                    Episodes = x.Episodes,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    //Studios
                    //Genres
                    //Themes
                    //Demographics 
                    //Source 
                    //Franchise
                }).FirstOrDefaultAsync(cancellationToken);

            return entity;
        }

        public async Task<IEnumerable<TitleDto>> GetValuesByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
        {
            var idList = ids.Distinct().ToList();
            if (idList.Count == 0)
            {
                return [];
            }

            var entities = await _dbContext.Titles.AsNoTracking()
                .Where(x => ids.Contains(x.TitleId))
                .Select(x => new TitleDto
                {
                    Id = x.TitleId,
                    Name = x.Name,
                    Url = x.Url,
                    OriginalName = x.OriginalName,
                    EnglishName = x.EnglishName,
                    Score = x.Score,
                    ScoredUsersCount = x.ScoredUsersCount,
                    Type = x.Type,
                    Episodes = x.Episodes,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    //Studios
                    //Genres
                    //Themes
                    //Demographics 
                    //Source 
                    //Franchise
                }).ToListAsync(cancellationToken);

            return entities;
        }

        public async Task<TitleDto?> GetValueByNameAsync(string name, CancellationToken cancellationToken = default)
        {
            var entity = await _dbContext.Titles
                .AsNoTracking().FirstOrDefaultAsync(x => x.Name == name, cancellationToken);

            return entity is null ? null : new TitleDto
            {
                Id = entity.TitleId,
                Name = entity.Name,
                Url = entity.Url,
                OriginalName = entity.OriginalName,
                EnglishName = entity.EnglishName,
                Score = entity.Score,
                ScoredUsersCount = entity.ScoredUsersCount,
                Type = entity.Type,
                Episodes = entity.Episodes,
                StartDate = entity.StartDate,
                EndDate = entity.EndDate,
                //Studios
                //Genres
                //Themes
                //Demographics 
                //Source 
                //Franchise
            };
        }

        public async Task<IEnumerable<TitleDto>> GetTitleDtosByFranchiseIdAsync(int franchiseId, CancellationToken cancellationToken = default)
        {
            return await _dbContext.Titles
                .AsNoTracking().Where(x => x.FranchiseId == franchiseId)
                .Select(x => new TitleDto
                {
                    Id = x.TitleId,
                    Name = x.Name,
                    Url = x.Url,
                    OriginalName = x.OriginalName,
                    EnglishName = x.EnglishName,
                    Score = x.Score,
                    ScoredUsersCount = x.ScoredUsersCount,
                    Type = x.Type,
                    Episodes = x.Episodes,
                    StartDate = x.StartDate,
                    EndDate = x.EndDate,
                    //Studios
                    //Genres
                    //Themes
                    //Demographics 
                    //Source 
                    //Franchise
                }).ToListAsync(cancellationToken);
        }

        public async Task UpdateAsync(TitleDto item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            var title = await _dbContext.Titles.FirstOrDefaultAsync(x => x.TitleId == item.Id, cancellationToken)
                  ?? throw new KeyNotFoundException($"Entity with Id {item.Id} not found.");

            title.Name = item.Name;
            title.Url = item.Url;
            title.OriginalName = item.OriginalName;
            title.EnglishName = item.EnglishName;
            title.Score = item.Score;
            title.ScoredUsersCount = item.ScoredUsersCount;
            title.Type = item.Type;
            title.Episodes = item.Episodes;
            title.StartDate = item.StartDate;
            title.EndDate = item.EndDate;
            //Studios
            //Genres
            //Themes
            //Demographics 
            //Source 
            //Franchise

            await _dbContext.SaveChangesAsync(cancellationToken);

        }

        public async Task UpdateRangeAsync(IEnumerable<TitleDto> items, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(items);
            var itemDictionary = items.GroupBy(x => x.Id).ToDictionary(x => x.Key, y => y.Last());

            var ids = itemDictionary.Keys.ToList();

            var titles = await _dbContext.Titles
                .Where(x => ids.Contains(x.TitleId))
                .ToListAsync(cancellationToken);

            var foundIds = new HashSet<int>(titles.Select(d => d.TitleId));

            var missing = ids.Except(foundIds).ToList();
            if (missing.Count > 0)
            {
                throw new KeyNotFoundException($"Entities with ids [{string.Join(", ", missing)}] not found.");
            }

            foreach (var title in titles)
            {
                var item = itemDictionary[title.TitleId];
                title.Name = item.Name;
                title.Url = item.Url;
                title.OriginalName = item.OriginalName;
                title.EnglishName = item.EnglishName;
                title.Score = item.Score;
                title.ScoredUsersCount = item.ScoredUsersCount;
                title.Type = item.Type;
                title.Episodes = item.Episodes;
                title.StartDate = item.StartDate;
                title.EndDate = item.EndDate;
                //Studios
                //Genres
                //Themes
                //Demographics 
                //Source 
                //Franchise
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
