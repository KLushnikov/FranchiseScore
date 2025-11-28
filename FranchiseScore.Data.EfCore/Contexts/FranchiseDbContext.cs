using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace FranchiseScore.Data.EfCore.Contexts
{
    public class FranchiseDbContext(DbContextOptions<FranchiseDbContext> options) : DbContext(options)
    {
        public DbSet<Title> Titles => Set<Title>();
        public DbSet<Studio> Studios => Set<Studio>();
        public DbSet<Genre> Genres => Set<Genre>();
        public DbSet<Theme> Themes => Set<Theme>();
        public DbSet<Demographic> Demographics => Set<Demographic>();
        public DbSet<Source> Sources => Set<Source>();
        public DbSet<Franchise> Franchises => Set<Franchise>();


        public DbSet<TitleStudio> TitleStudios => Set<TitleStudio>();
        public DbSet<TitleGenre> TitleGenres => Set<TitleGenre>();
        public DbSet<TitleTheme> TitleThemes => Set<TitleTheme>();
        public DbSet<TitleDemographic> TitleDemographics => Set<TitleDemographic>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
            base.OnModelCreating(modelBuilder);
        }
    }
}
