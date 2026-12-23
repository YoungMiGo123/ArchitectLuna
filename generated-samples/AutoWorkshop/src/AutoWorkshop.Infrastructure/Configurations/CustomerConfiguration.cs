using AutoWorkshop.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AutoWorkshop.Infrastructure.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(200);
        builder.Property(x => x.PreferredContact).HasConversion<string>().HasDefaultValue(global::AutoWorkshop.Domain.Enums.CustomerPreferredContact.Email).ValueGeneratedNever();
        builder.HasIndex(x => x.Email).IsUnique();

        // Your own indexes and constraints. Kept when the solution is regenerated:
        // <architect:region name="configuration">
        // </architect:region>
    }
}
