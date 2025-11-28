using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class TitleThemeConfiguration : IEntityTypeConfiguration<TitleTheme>
    {
        public void Configure(EntityTypeBuilder<TitleTheme> builder)
        {
            builder.HasKey(ts => new { ts.TitleId, ts.ThemeId });

            builder.HasOne(ts => ts.Title)
                .WithMany(t => t.TitleThemes)
                .HasForeignKey(ts => ts.TitleId);

            builder.HasOne(ts => ts.Theme)
                .WithMany(t => t.TitleThemes)
                .HasForeignKey(ts => ts.ThemeId);
        }
    }
}
