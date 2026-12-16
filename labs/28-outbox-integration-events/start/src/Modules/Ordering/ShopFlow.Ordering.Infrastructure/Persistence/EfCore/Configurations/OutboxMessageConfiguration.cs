using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.BuildingBlocks.Application;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>Lab 28: the outbox table lives in Ordering's schema — written in the same transaction as the orders.</summary>
internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> message)
    {
        message.ToTable("OutboxMessages");
        message.HasKey(m => m.Id);
        message.Property(m => m.Id).ValueGeneratedNever();
        message.Property(m => m.Sequence).UseIdentityByDefaultColumn();   // bigint identity: the publishing order
        message.Property(m => m.Type).HasMaxLength(300);
        message.Property(m => m.Content).HasColumnType("jsonb");
        message.Property(m => m.LastError).HasMaxLength(2000);

        // The relay asks "what is still pending, oldest first?" every few seconds. A PARTIAL index keeps that cheap:
        // it only contains the few pending rows, however many millions were already published.
        message.HasIndex(m => m.Sequence).HasFilter("\"ProcessedAt\" IS NULL").HasDatabaseName("IX_OutboxMessages_Pending");
    }
}
