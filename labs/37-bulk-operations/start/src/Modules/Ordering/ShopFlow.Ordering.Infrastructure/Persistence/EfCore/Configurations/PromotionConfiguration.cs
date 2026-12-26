using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Ordering.Domain.Orders.Promotions;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

/// <summary>
/// Lab 36 — the promotions store. The segment is stored by NAME (a smart enum, Lab 22), never as an expression: the
/// database holds Marketing's choice, the code holds the rule. The seed row (WELCOME-VIP) is inserted by the
/// AddPromotions migration itself (complex types cannot be seeded with HasData).
/// </summary>
internal sealed class PromotionConfiguration : IEntityTypeConfiguration<Promotion>
{
    public void Configure(EntityTypeBuilder<Promotion> promotion)
    {
        promotion.ToTable("Promotions");
        promotion.HasKey(p => p.Id);
        promotion.Property(p => p.Id).HasConversion(id => id.Value, value => new PromotionId(value)).ValueGeneratedNever();
        promotion.Property(p => p.Code).HasMaxLength(30);
        promotion.HasIndex(p => p.Code).IsUnique();
        promotion.Property(p => p.PercentOff).HasPrecision(5, 2);
        promotion.ComplexProperty(p => p.Threshold, m => m.MapMoney("Threshold"));
        promotion.Property(p => p.Segment)
            .HasConversion(segment => segment.Name, name => PromotionSegment.FromName(name))
            .HasMaxLength(40);
        promotion.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        promotion.Property(p => p.StartsAt);
        promotion.Property(p => p.EndsAt);
        promotion.HasIndex(p => p.Status);   // the checkout asks for the active ones on every order
        promotion.Ignore(p => p.Audience);
        promotion.Ignore(p => p.Eligibility);
        promotion.Ignore(p => p.Label);
        promotion.Ignore(p => p.DomainEvents);
        promotion.Property<uint>("Version").IsRowVersion();   // two Marketing users pausing and ending at once (Lab 18)
    }
}
