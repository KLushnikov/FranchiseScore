using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class TitleConfiguration : IEntityTypeConfiguration<Title>
    {
        internal static readonly double[] value = [0.0, 10.0];

        public void Configure(EntityTypeBuilder<Title> builder)
        {
            builder.HasKey(e => e.TitleId);
            builder.Property(e => e.TitleId)
                .ValueGeneratedOnAdd();

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(e => e.Url)
                .IsRequired();

            builder.Property(e => e.OriginalName)
                .IsRequired(false)
                .HasMaxLength(150);

            builder.Property(e => e.EnglishName)
                .IsRequired(false)
                .HasMaxLength(250);

            builder.Property(e => e.Score)
                .HasConversion(v => (int)(v * 100), 
                                v => v / 100m)
                .HasColumnType("INTEGER");

            builder.Property(e => e.Episodes);

            builder.Property(e => e.StartDate)
                .IsRequired(false);

            builder.Property(e => e.EndDate)
                .IsRequired(false);

            builder.Property(e => e.ScoredUsersCount)
                .HasDefaultValue(0);

            builder.HasMany(t => t.TitleStudios)
                .WithOne(ts => ts.Title)
                .HasForeignKey(ts => ts.TitleId);

            builder.HasMany(t => t.TitleGenres)
                .WithOne(tg => tg.Title)
                .HasForeignKey(tg => tg.TitleId);

            builder.HasMany(t => t.TitleThemes)
                .WithOne(th => th.Title)
                .HasForeignKey(th => th.TitleId);

            builder.HasMany(t => t.TitleDemographics)
                .WithOne(td => td.Title)
                .HasForeignKey(td => td.TitleId);

            builder.HasOne(t => t.Source).WithMany(s => s.Titles)
                .HasForeignKey(t => t.SourceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Franchise).WithMany(f => f.Titles)
                .HasForeignKey(t => t.FranchiseId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
