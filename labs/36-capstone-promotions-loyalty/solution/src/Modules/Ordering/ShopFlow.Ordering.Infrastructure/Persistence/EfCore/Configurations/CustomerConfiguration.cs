using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> customer)
    {
        customer.ToTable("Customers");
        customer.HasKey(c => c.Id);
        customer.Property(c => c.Id).HasConversion(id => id.Value, value => new CustomerId(value)).ValueGeneratedNever();
        customer.Property(c => c.Name).HasMaxLength(200);
        customer.Property(c => c.Email).HasConversion(ValueObjectMapping.EmailConverter).HasMaxLength(254);
        customer.HasIndex(c => c.Email).IsUnique();
        // Lab 22: a smart enum is stored by NAME (same text column as the old enum → no migration). Reading an unknown
        // name throws: the database only ever contains names we wrote.
        customer.Property(c => c.Tier)
            .HasConversion(tier => tier.Name, name => MembershipTier.FromName(name))
            .HasMaxLength(20);
        customer.Ignore(c => c.DomainEvents);

        // Lab 36 — EXPAND/CONTRACT. The points moved to the Loyalty context; the column stays (shadow property, never
        // written by the domain) until Loyalty's initial load has copied it in production. The next release drops it.
        // Dropping it in the same release would lose every balance if the copy had to be run again.
        customer.Property<int>("LoyaltyPoints");

        // The two demo customers of the .http file (same ids as InMemoryCustomerRepository.WithDemoCustomers).
        customer.HasData(
            new { Id = DemoCustomers.Regular, Name = "Nguyen An", Email = new Email("an@example.com"), Tier = MembershipTier.Regular, LoyaltyPoints = 0, PaidOrders = 0 },
            new { Id = DemoCustomers.Gold, Name = "Tran Linh", Email = new Email("linh@example.com"), Tier = MembershipTier.Gold, LoyaltyPoints = 0, PaidOrders = 0 });
    }
}
