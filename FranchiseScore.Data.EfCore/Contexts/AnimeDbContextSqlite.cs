using Microsoft.EntityFrameworkCore;

namespace FranchiseScore.Data.EfCore.Contexts
{
    public class AnimeDbContextSqlite : AnimeDbContext
    {
        public AnimeDbContextSqlite()
        {
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite($"Data Source=anime.db");
            }
        }
    }
}
