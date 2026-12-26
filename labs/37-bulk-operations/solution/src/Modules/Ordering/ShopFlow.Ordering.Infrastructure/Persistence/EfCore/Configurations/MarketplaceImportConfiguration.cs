using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>Lab 37: the staging tables. No length limits on what the marketplace wrote: judging it is the import's job.</summary>
internal sealed class MarketplaceImportConfiguration : IEntityTypeConfiguration<MarketplaceImport>, IEntityTypeConfiguration<MarketplaceImportRow>
{
    public void Configure(EntityTypeBuilder<MarketplaceImport> import)
    {
        import.ToTable("MarketplaceImports");
        import.HasKey(i => i.Id);
        import.Property(i => i.Id).ValueGeneratedNever();
        import.Property(i => i.Marketplace).HasMaxLength(20);
        import.Property(i => i.Account).HasConversion(id => id.Value, value => new CustomerId(value));
    }

    public void Configure(EntityTypeBuilder<MarketplaceImportRow> row)
    {
        row.ToTable("MarketplaceImportRows");
        row.HasKey(r => new { r.ImportId, r.RowNo });
        row.HasOne<MarketplaceImport>().WithMany().HasForeignKey(r => r.ImportId);
        row.Property(r => r.Payload).HasColumnType("jsonb");
        row.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        row.Property(r => r.Problem).HasMaxLength(100);
    }
}
