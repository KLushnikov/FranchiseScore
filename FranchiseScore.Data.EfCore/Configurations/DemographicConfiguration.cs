using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class DemographicConfiguration : IEntityTypeConfiguration<Demographic>
    {
        public void Configure(EntityTypeBuilder<Demographic> builder)
        {
            builder.HasKey(e => e.DemographicId);

            builder.Property(e => e.DemographicId)
                .ValueGeneratedOnAdd();

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(e => e.Name)
                .IsUnique();

            builder.HasMany(t => t.TitleDemographics)
                .WithOne(ts => ts.Demographic)
                .HasForeignKey(ts => ts.DemographicId);
        }
    }
}
