# Lab 10 — Domain Services: "Logic tính giá dùng cả Product, Customer và Coupon thì đặt ở đâu?"

> Module 1 · ~3 giờ · Yêu cầu: Lab 09 · Jira: `TECH-186`

## 🎫 Ticket

> **SF-1106** · Người báo: **Linh (Marketing)** + **Support** · Ưu tiên: **High**
>
> "Ra mắt hạng thành viên (Silver 3%, Gold 5%) và coupon. Luật: **không cộng dồn** — khách được ưu đãi tốt hơn; phí ship
> 30.000 đ, **miễn phí từ 500.000 đ sau giảm giá**. Tuần đầu: trang giỏ hàng báo khách Gold trả 4.250.000 đ, đến lúc thanh
> toán lại là 4.500.000 đ — hai màn hình tự tính giá theo hai cách. Và luật 'tối đa 3 đơn chưa thanh toán' bị gỡ ra khỏi
> Customer ở Lab 09 giờ chưa ai kiểm tra."

**Nhiệm vụ:** đặt luật giá vào **domain service** `PricingService`, luật "3 đơn" vào `UnpaidOrdersPolicy`;
`PlaceOrderHandler` (application service) chỉ điều phối. 22 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Luật không thuộc về một entity nào

Giá phụ thuộc **Order** (subtotal), **Customer** (hạng) và **Coupon** (hạn, điều kiện). Đặt ở đâu?

| Đặt vào | Vấn đề |
|---|---|
| `Order` | Order phải biết hạng khách và luật coupon → Ordering ôm luật của Customer/Marketing |
| `Customer` | Customer tính giá đơn hàng? Sai trách nhiệm |
| `Coupon` | Coupon biết về hạng thành viên để so sánh "cái nào tốt hơn"? |
| Controller / Application | **Bug của ticket**: mỗi use case tự tính → lệch nhau |
| ✅ **Domain Service** | Một chỗ, tên theo UL ("Pricing"), nhận cả ba thứ làm tham số |

### Domain Service vs Application Service vs Infrastructure Service

| | Domain Service | Application Service | Infrastructure Service |
|---|---|---|---|
| Chứa | **Luật nghiệp vụ** không thuộc tự nhiên về entity/VO nào | **Điều phối** use case: load, gọi domain, lưu, transaction | Kỹ thuật: gửi mail, gọi API, file |
| Ra quyết định nghiệp vụ? | ✅ | ❌ | ❌ |
| Trạng thái | Stateless | Stateless | Tuỳ |
| Ở layer | Domain | Application | Infrastructure (implement port) |
| ShopFlow | `PricingService`, `UnpaidOrdersPolicy` | `PlaceOrderHandler` | `InMemoryCouponRepository`, sau này `SmtpEmailSender` |

> Cẩn thận lạm dụng: nếu luật thuộc **một** entity, đặt trong entity. Domain service quá nhiều → anemic domain model.

### Domain model trilemma (Khorikov)

Ba thuộc tính, **không thể có cả ba**:

| Lựa chọn | Completeness (mọi luật trong domain) | Purity (domain không I/O) | Performance |
|---|---|---|---|
| Đẩy mọi đọc/ghi ra rìa, domain nhận dữ liệu | ✅ | ✅ | ❌ có thể đọc thừa |
| Inject repository vào domain | ✅ | ❌ | ✅ |
| Tách quyết định: một phần ở controller | ❌ | ✅ | ✅ |

`UnpaidOrdersPolicy` minh hoạ lựa chọn khuyến nghị (**purity**): handler **đếm** đơn chưa thanh toán (I/O ở rìa), policy
**quyết định** (luật ở domain). Hai checkout đồng thời có thể lọt → corrective policy: huỷ đơn chưa thanh toán sau 24h.

### Truyền domain service vào aggregate (double dispatch)

```csharp
order.Place(pricing, customer.Tier, coupon, today);

// bên trong Order:
public void Place(PricingService pricing, CustomerTier tier, Coupon? coupon, DateOnly today)
{
    EnsureDraft();
    Place(pricing.Quote(this, tier, coupon, today));   // báo giá cho CHÍNH NÓ, ngay lúc này
}
```

Order không thể nhận nhầm báo giá của đơn khác hay báo giá cũ trước khi đổi dòng hàng. `PricingService` **pure** (không
repository, không đồng hồ — `today` được truyền vào) nên an toàn khi đưa vào aggregate.

## 🛠️ Giải quyết

```powershell
cd labs/10-domain-services/start
dotnet test   # 22 đỏ — TODO ở PricingService.cs và UnpaidOrdersPolicy.cs
```

### Bước 1 — Đọc những gì đã có

- `Customer.Tier` (`CustomerTier`), `Coupon` (VO: code, %, mức tối thiểu, hạn), `PriceQuote` (VO: subtotal, discount,
  shipping, total, lý do).
- `Order.Place(pricing, tier, coupon, today)`, `Order.Price`, `Order.AmountDue` — `ConfirmPayment` giờ so với `AmountDue`.
- Port mới: `ICustomerRepository`, `ICouponRepository`, `IOrderRepository.CountAwaitingPaymentAsync`.

### Bước 2 — `PricingService.Quote`

```csharp
public PriceQuote Quote(Order order, CustomerTier tier, Coupon? coupon, DateOnly today)
{
    var subtotal = order.TotalAmount;
    var (discount, reason) = MemberDiscount(subtotal, tier);
    if (coupon is not null)
    {
        var couponDiscount = CouponDiscount(subtotal, coupon, today);   // hết hạn / chưa đủ mức → DomainException
        if (couponDiscount > discount)
            (discount, reason) = (couponDiscount, $"Coupon {coupon.Code}");   // không cộng dồn
    }
    var shipping = subtotal - discount >= FreeShippingThreshold ? Money.Zero(subtotal.Currency) : StandardShippingFee;
    return new PriceQuote(subtotal, discount, shipping, reason);
}
```

### Bước 3 — `UnpaidOrdersPolicy`

`ordersAwaitingPayment >= 3` → `DomainException` với câu khách hiểu được.

### Bước 4 — Đọc `PlaceOrderHandler`: application service mỏng

```csharp
var customer = await customers.GetAsync(...) ?? throw new DomainException("Unknown customer.");   // 1. lấy dữ liệu
var coupon = ...;
unpaidOrders.EnsureCustomerMayPlaceAnother(await orders.CountAwaitingPaymentAsync(customer.Id, ct)); // 2. domain quyết
var order = Order.StartCheckout(customer.Id, customer.Email);
...
order.Place(pricing, customer.Tier, coupon, DateOnly.FromDateTime(clock.GetLocalNow().DateTime));
await orders.AddAsync(order, ct);                                                                      // 3. lưu
```

`TimeProvider` (BCL) cho thời gian → test dùng `FakeTimeProvider` (package `Microsoft.Extensions.TimeProvider.Testing`).
Domain service đăng ký **singleton** (stateless).

```powershell
dotnet test   # solution: 132 test xanh
dotnet run --project src/ShopFlow.Api   # thử 3 request trong ShopFlow.Api.http (khách demo Regular/Gold, coupon)
```

## 💥 Break & Fix

**A — Logic giá rò ra Application (bug của ticket)**
1. Viết thêm `QuoteCartHandler` cho trang giỏ hàng, tự tính: `discount = tier == Gold ? 5% : 0; if (coupon) discount += 10%`.
2. Chạy cùng dữ liệu với test `Discounts_do_not_stack_the_customer_gets_the_better_one`: giỏ hàng báo giảm 15%, checkout
   giảm 10% → lệch, đúng như ticket.
3. **Fix:** `QuoteCartHandler` gọi `PricingService.Quote(...)` — luật chỉ có một bản.

**B — Domain service "tự lấy giờ cho tiện"**
1. Trong `PricingService` thêm `private readonly TimeProvider _clock = TimeProvider.System;` và dùng `_clock` thay cho
   tham số `today`.
2. `dotnet test` → `A_domain_service_is_stateless(PricingService)` **đỏ**. Thêm nữa: không còn cách nào viết test
   *"coupon hợp lệ vào đúng ngày cuối"* mà không phụ thuộc ngày chạy test.
3. **Fix:** giữ `today` là tham số; giờ hệ thống lấy ở rìa (`TimeProvider` trong handler).

## 🔭 Quan sát

- `GET /orders/{id}` của khách Gold + `WELCOME10`: `discount = 500000`, `shippingFee = 0`, `amountDue = 4500000`.
- Coupon `BLACKFRIDAY` (hết hạn 2026-11-30) → 400 với câu báo lỗi từ domain.
- Đếm `if` trong `PlaceOrderHandler`: chỉ có các `?? throw` "không tìm thấy" — không có `if` nghiệp vụ nào.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Phân biệt được domain / application / infrastructure service với ví dụ ShopFlow.
- [ ] Giải thích được trilemma và vì sao `UnpaidOrdersPolicy` nhận `int` thay vì `IOrderRepository`.
- [ ] Giải thích được vì sao `Order.Place` nhận `PricingService` thay vì nhận `PriceQuote` từ bên ngoài.

## 🎤 Góc phỏng vấn

<details><summary>1. Domain service khác application service thế nào?</summary>

Domain service chứa logic nghiệp vụ không thuộc tự nhiên về một entity/VO (thường liên quan nhiều aggregate), đặt tên theo
UL, stateless. Application service điều phối use case (load, gọi domain, lưu, transaction, bảo mật), không ra quyết định
nghiệp vụ.
</details>

<details><summary>2. Khi nào tạo domain service? Khi nào là lạm dụng?</summary>

Khi luật cần dữ liệu của nhiều aggregate/đối tượng hoặc thông tin bên ngoài, và gán cho một entity sẽ làm sai trách nhiệm.
Lạm dụng khi luật của một entity bị kéo ra service → entity chỉ còn getter/setter (anemic).
</details>

<details><summary>3. Domain service có được dùng repository không?</summary>

Được nhưng có giá: mất purity, khó test, I/O ẩn trong domain. Thường tốt hơn: application service lấy dữ liệu rồi truyền
vào (purity hơn completeness — Khorikov). Nếu không thể (dữ liệu quá lớn) thì inject port vào domain service và chấp nhận
đánh đổi một cách có ý thức.
</details>

<details><summary>4. DDD trilemma là gì?</summary>

Không thể đồng thời có domain model completeness, purity và performance. Phải chọn hai. Khuyến nghị thường gặp: giữ purity,
hy sinh completeness ở mức đọc dữ liệu (đọc ở rìa), hoặc hy sinh performance nếu chấp nhận được.
</details>

<details><summary>5. Có nên truyền domain service vào method của aggregate?</summary>

Có, khi aggregate cần một phép tính/luật từ bên ngoài cho chính nó (double dispatch): đảm bảo luật áp dụng đúng lúc, đúng
đối tượng. Chỉ nên truyền service pure; service có I/O thì nên gọi ở application layer.
</details>

**Mẫu STAR:**
> **S:** Giỏ hàng và checkout tự tính giá theo hai cách, khách Gold thấy hai con số. **T:** Một nguồn sự thật cho giá.
> **A:** Đưa luật giá vào domain service `PricingService` (pure, stateless), aggregate tự xin báo giá khi đặt; application
> service chỉ lấy dữ liệu và điều phối; luật "3 đơn chưa thanh toán" thành policy nhận số đếm từ rìa. **R:** Mọi màn hình
> cùng một giá; luật giá test bằng unit test mili giây, không cần DB.

## 📚 Đọc thêm

- ⭐ [Domain services vs Application services — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/domain-vs-application-services/) — ranh giới hai loại service.
- ⭐ [Domain model purity vs. completeness (DDD Trilemma) — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/domain-model-purity-completeness/) — ba lựa chọn và khuyến nghị.
- [Using tactical DDD to design microservices — Azure](https://learn.microsoft.com/en-us/azure/architecture/microservices/model/tactical-ddd) — mục *Domain and application services*.
- [Evans Classification — Martin Fowler](https://martinfowler.com/bliki/EvansClassification.html) — Service là loại thứ ba của domain object.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Đặt tên `OrderManager`, `PricingHelper` | Tên kỹ thuật, không theo UL | Tên theo nghiệp vụ: `PricingService.Quote`, `UnpaidOrdersPolicy` |
| Domain service có field/cache | Có trạng thái → khó dự đoán, không thread-safe | Stateless; cache là việc của hạ tầng |
| `DateTime.Now` trong domain | I/O ẩn (đồng hồ) → test phụ thuộc ngày chạy | Truyền `today` vào; `TimeProvider` ở rìa |
| Domain service cho mọi thứ | Anemic model | Luật của một entity → đặt trong entity |
| Application service có `if (tier == Gold)` | Luật nghiệp vụ ở sai layer | Gọi domain service |
| `Money * 0.05m` với VND ra số lẻ | Quên làm tròn | `Money` tự làm tròn theo tiền tệ (Lab 06) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
