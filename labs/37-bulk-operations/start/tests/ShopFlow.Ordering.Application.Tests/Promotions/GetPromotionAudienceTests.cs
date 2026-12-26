using ShopFlow.Ordering.Application.Promotions;
using ShopFlow.Ordering.Domain.Customers;
using ShopFlow.SharedKernel;
using ShopFlow.Ordering.Infrastructure.Persistence;

namespace ShopFlow.Ordering.Application.Tests.Promotions;

public class GetPromotionAudienceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly InMemoryCustomerRepository _customers = new();

    private GetPromotionAudienceHandler Handler() => new(InMemoryPromotionRepository.WithDemoPromotions(), new InMemoryCustomerReadModel(_customers));

    private async Task Add(MembershipTier tier, int paidOrders)
    {
        var customer = CustomerMother.Unique(tier: tier);
        for (var i = 0; i < paidOrders; i++) customer.RecordPaidOrder();
        await _customers.AddAsync(customer);
    }

    [Fact]
    public async Task The_audience_counts_vip_members_and_first_time_buyers()
    {
        await Add(MembershipTier.Gold, 4);       // VIP
        await Add(MembershipTier.Platinum, 0);   // VIP and first-time: counted once
        await Add(MembershipTier.Regular, 0);    // first-time
        await Add(MembershipTier.Silver, 1);     // neither
        await Add(MembershipTier.Regular, 2);    // neither

        var audience = (await Handler().HandleAsync(new GetPromotionAudienceQuery("welcome-vip"), Ct)).ShouldSucceed();

        audience.ShouldBe(new PromotionAudienceDto("WELCOME-VIP", "(VIP member OR first-time buyer)", 3));
    }

    [Fact]
    public async Task An_unknown_promotion_is_not_found() =>
        (await Handler().HandleAsync(new GetPromotionAudienceQuery("BLACK-FRIDAY"), Ct)).ShouldFailWith("promotion.not_found");
}
