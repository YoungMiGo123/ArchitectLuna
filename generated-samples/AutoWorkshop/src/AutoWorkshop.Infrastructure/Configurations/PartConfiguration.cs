using AutoWorkshop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoWorkshop.Infrastructure.Configurations;

public sealed class PartConfiguration : IEntityTypeConfiguration<Part>
{
    public void Configure(EntityTypeBuilder<Part> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Sku).HasMaxLength(40);
        builder.Property(x => x.StockQuantity).HasDefaultValue(0).ValueGeneratedNever();
        builder.HasIndex(x => x.Sku).IsUnique();

        // Your own indexes and constraints. Kept when the solution is regenerated:
        // <architect:region name="configuration">
        // </architect:region>
    }
}
