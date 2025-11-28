using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class TitleDemographicConfiguration : IEntityTypeConfiguration<TitleDemographic>
    {
        public void Configure(EntityTypeBuilder<TitleDemographic> builder)
        {
            builder.HasKey(ts => new { ts.TitleId, ts.DemographicId });

            builder.HasOne(ts => ts.Title)
                .WithMany(t => t.TitleDemographics)
                .HasForeignKey(ts => ts.TitleId);

            builder.HasOne(ts => ts.Demographic)
                .WithMany(t => t.TitleDemographics)
                .HasForeignKey(ts => ts.DemographicId);
        }
    }
}
