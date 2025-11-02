using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class TitleGenreConfiguration : IEntityTypeConfiguration<TitleGenre>
    {
        public void Configure(EntityTypeBuilder<TitleGenre> builder)
        {
            builder.HasKey(ts => new { ts.TitleId, ts.GenreId });

            builder.HasOne(ts => ts.Title)
                .WithMany(t => t.TitleGenres)
                .HasForeignKey(ts => ts.TitleId);

            builder.HasOne(ts => ts.Genre)
                .WithMany(t => t.TitleGenres)
                .HasForeignKey(ts => ts.GenreId);
        }
    }
}
