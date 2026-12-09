namespace ShopFlow.Legacy.Tests;

// TODO Lab 00: write characterization tests that PIN DOWN the current (buggy) behaviour of SF-1001.
// A characterization test asserts what the system DOES today, not what it SHOULD do.
// Name each test after the bug and write the correct business rule in a comment.
//
//  1. Ordering 3 iPhones when stock = 1 is accepted and stock becomes -2          (POST /api/orders)
//  2. The marketplace import oversells too                                         (POST /api/import/marketplace-orders)
//  3. Coupon SALE10 is also applied to the shipping fee (1 AirPods → 4,527,000 instead of 4,530,000)
//  4. Changing the shipping address silently drops the coupon discount            (PUT /api/orders/{id}/address)
//  5. A cancelled order can still be shipped                                       (POST cancel, then POST admin ship)
//
// Use LegacyApp (in-memory app + fresh SQLite file per test). See README § 🛠️ Giải quyết.
public class CharacterizationTests
{
}
