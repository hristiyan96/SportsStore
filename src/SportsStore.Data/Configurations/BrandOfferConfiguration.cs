using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SportsStore.Core.Entities;

namespace SportsStore.Data.Configurations;

public class BrandOfferConfiguration : IEntityTypeConfiguration<BrandOffer>
{
    public void Configure(EntityTypeBuilder<BrandOffer> builder)
    {
        builder.Property(o => o.BrandName).HasMaxLength(80).IsRequired();
        builder.Property(o => o.Country).HasMaxLength(80).IsRequired();
        builder.Property(o => o.ContactName).HasMaxLength(120).IsRequired();
        builder.Property(o => o.Email).HasMaxLength(160).IsRequired();
        builder.Property(o => o.Note).HasMaxLength(1000).IsRequired();
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasOne(o => o.Brand)
            .WithMany()
            .HasForeignKey(o => o.BrandId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
