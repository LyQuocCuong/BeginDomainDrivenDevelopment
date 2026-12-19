using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopFlow.Ordering.Domain.Carts;
using ShopFlow.Ordering.Domain.Customers;

namespace ShopFlow.Ordering.Infrastructure.Persistence.EfCore.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> cart)
    {
        cart.ToTable("Carts");
        cart.HasKey(c => c.Id);
        cart.Property(c => c.Id).HasConversion(id => id.Value, value => new CartId(value)).ValueGeneratedNever();
        cart.Property(c => c.CustomerId).HasConversion(id => id.Value, value => new CustomerId(value));
        cart.HasIndex(c => c.CustomerId).IsUnique();

        cart.OwnsMany(c => c.Items, item =>
        {
            item.ToTable("CartItems");
            item.WithOwner().HasForeignKey("CartId");
            item.Property<int>("Id");
            item.HasKey("CartId", "Id");
            item.Property(i => i.Sku).HasConversion(ValueObjectMapping.SkuConverter).HasMaxLength(20);
            item.Property(i => i.Quantity).HasConversion(ValueObjectMapping.QuantityConverter);
        });
        cart.Navigation(c => c.Items).HasField("_items").UsePropertyAccessMode(PropertyAccessMode.Field);
        cart.Ignore(c => c.IsEmpty);
        cart.Ignore(c => c.DomainEvents);
    }
}
