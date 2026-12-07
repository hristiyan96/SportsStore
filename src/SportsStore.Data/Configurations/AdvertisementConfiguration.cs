using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportsStore.Core.Entities;
using SportsStore.Data.Seeding;

namespace SportsStore.Data.Configurations;

public class AdvertisementConfiguration : IEntityTypeConfiguration<Advertisement>
{
    public void Configure(EntityTypeBuilder<Advertisement> builder)
    {
        builder.Property(a => a.Title).HasMaxLength(80).IsRequired();
        builder.Property(a => a.Message).HasMaxLength(240).IsRequired();
        builder.Property(a => a.TargetPath).HasMaxLength(200).IsRequired();
        builder.HasData(AdvertisementSeed.Advertisements);
    }
}
