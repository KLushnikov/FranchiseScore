using FranchiseScore.Data.EfCore.Tables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FranchiseScore.Data.EfCore.Configurations
{
    internal class FranchiseConfiguration : IEntityTypeConfiguration<Franchise>
    {
        internal static readonly double[] value = [0.0, 10.0];

        public void Configure(EntityTypeBuilder<Franchise> builder)
        {
            builder.HasKey(e => e.FranchiseId);
            builder.Property(e => e.FranchiseId)
                .ValueGeneratedOnAdd();

            builder.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(e => e.Name)
                .IsUnique();

            builder.Property(e => e.Score)
                .HasConversion(v => (int)(v * 100),
                                v => v / 100m)
                .HasColumnType("INTEGER");
        }
    }
}
