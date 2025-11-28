using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class TitleStudioConfiguration : IEntityTypeConfiguration<TitleStudio>
    {
        public void Configure(EntityTypeBuilder<TitleStudio> builder)
        {
            builder.HasKey(ts => new { ts.TitleId, ts.StudioId });

            builder.HasOne(ts => ts.Title)
                .WithMany(t => t.TitleStudios)
                .HasForeignKey(ts => ts.TitleId);

            builder.HasOne(ts => ts.Studio)
                .WithMany(t => t.TitleStudios)
                .HasForeignKey(ts => ts.StudioId);
        }
    }
}
