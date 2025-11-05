using Microsoft.EntityFrameworkCore;

namespace FranchiseScore.Data.EfCore.Contexts
{
    public class FranchiseDbContextSqlite : FranchiseDbContext
    {
        public FranchiseDbContextSqlite()
        {
            Database.EnsureCreated();
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlite($"Data Source=local.db");
            }
        }
    }
}
