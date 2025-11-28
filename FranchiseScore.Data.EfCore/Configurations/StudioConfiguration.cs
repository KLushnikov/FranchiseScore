using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class StudioConfiguration : IEntityTypeConfiguration<Studio>
    {
        public void Configure(EntityTypeBuilder<Studio> builder)
        {
            builder.HasKey(e => e.StudioId);
            builder.Property(e => e.StudioId)
                .ValueGeneratedOnAdd();

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(e => e.Name)
                .IsUnique();

            builder.HasMany(t => t.TitleStudios)
                .WithOne(ts => ts.Studio)
                .HasForeignKey(ts => ts.StudioId);
        }
    }
}
