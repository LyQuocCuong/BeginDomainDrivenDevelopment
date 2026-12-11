using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Domain.Customers;
using ShopFlow.Domain.SharedKernel;

namespace ShopFlow.Infrastructure.Persistence.EfCore.Configurations;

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
        customer.Property(c => c.Tier).HasConversion<string>().HasMaxLength(20);
        customer.Ignore(c => c.DomainEvents);

        // The two demo customers of the .http file (same ids as InMemoryCustomerRepository.WithDemoCustomers).
        customer.HasData(
            new { Id = DemoCustomers.Regular, Name = "Nguyen An", Email = new Email("an@example.com"), Tier = CustomerTier.Regular, LoyaltyPoints = 0 },
            new { Id = DemoCustomers.Gold, Name = "Tran Linh", Email = new Email("linh@example.com"), Tier = CustomerTier.Gold, LoyaltyPoints = 0 });
    }
}
