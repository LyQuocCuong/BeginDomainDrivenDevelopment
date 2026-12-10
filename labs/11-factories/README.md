# Lab 11 — Factories: "Tạo Order phức tạp, constructor 12 tham số"

> Module 1 · ~2,5 giờ · Yêu cầu: Lab 10 · Jira: `TECH-187`

## 🎫 Ticket

> **SF-1107** · Người báo: **Tuấn (Tech Lead)** + **Bảo mật** · Ưu tiên: **High**
>
> "Ba vấn đề cùng gốc '**tạo object**':
> 1. Code cũ có `new Order(id, customerId, email, street, ward, district, city, status, lines, subtotal, discount, shipping)`
>    — 12 tham số, hai lần truyền nhầm `discount` với `shipping`.
> 2. API checkout nhận **giá do client gửi lên** (`PlaceOrderLine.UnitPrice`) — ai sửa request là mua iPhone giá 1 đồng.
> 3. Test nào cũng tự `StartCheckout` + `AddLine` + `Place` + `ConfirmPayment`… 10 dòng chỉ để có 'một đơn đã thanh toán'."

**Nhiệm vụ:** factory method `Cart.Checkout(...)` tạo Order từ giỏ + **giá catalog**; tách `Customer.Register` /
`Customer.Reconstitute`; viết **Test Data Builder** `OrderBuilder`. 11 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Tạo aggregate là nghiệp vụ, không phải `new`

Một Order **hợp lệ ngay từ khi sinh ra** cần: chủ sở hữu, dòng hàng có giá **đúng lúc này**, tiền tệ đúng, ≤ 20 dòng…
Constructor dài + public setter đẩy trách nhiệm "lắp cho đúng" sang mọi caller → mỗi caller một kiểu, có caller quên.

**Factory** trong DDD: đóng gói logic tạo phức tạp, trả về aggregate **đã thoả mọi invariant**, đặt tên theo UL.

| Dạng factory | Khi nào | ShopFlow |
|---|---|---|
| **Static factory method** trên chính aggregate | Tạo mới đơn giản, cần tên rõ nghĩa | `Order.StartCheckout(...)`, `Customer.Register(...)`, `Cart.StartFor(...)` |
| **Factory method trên aggregate khác** | Aggregate A có dữ liệu để sinh aggregate B | `cart.Checkout(email, prices)` → `Order` |
| **Factory class / domain service** | Cần nhiều nguồn, logic tạo dài | (chưa cần — tách khi `Checkout` phình) |
| **Reconstitution** | Dựng lại aggregate **đã tồn tại** từ storage — không áp luật "tạo mới" | `Customer.Reconstitute(id, ...)`; EF Core dùng constructor private (Lab 16) |
| **Builder** (GoF) | Nhiều tham số tuỳ chọn, tạo từng bước — rất hợp **test data** | `OrderBuilder` trong test |

### Tạo mới vs dựng lại (reconstitution)

`Register` sinh **Id mới** và có thể áp luật tạo mới (gửi mail chào mừng — Lab 12, hạng mặc định Regular). `Reconstitute`
giữ **Id đã lưu**, không phát event, không áp luật tạo mới — vì khách đó đã tồn tại từ trước. Gộp hai việc vào một constructor
public → ai cũng `new` được khách với Id tuỳ ý.

### `Cart.Checkout`: một aggregate sinh aggregate khác

```csharp
public Order Checkout(Email customerEmail, PriceList prices)
{
    if (IsEmpty) throw new DomainException("An empty cart cannot be checked out.");
    var order = Order.StartCheckout(CustomerId, customerEmail);
    foreach (var item in _items)
        order.AddLine(item.Sku, item.Quantity, prices.PriceOf(item.Sku));  // giá từ catalog, không từ client
    return order;
}
```

- Factory **dùng method công khai của Order** → mọi invariant của Order vẫn được kiểm (giỏ 50 sản phẩm nhưng đơn tối đa 20
  dòng → factory thất bại đúng như luật).
- Factory **không xoá giỏ**: xoá giỏ là sửa aggregate thứ hai trong cùng transaction (Lab 09). Lab 12 xoá giỏ khi nhận event
  `OrderPlaced`.
- `PriceList` do application lấy qua port `ICatalogPrices` (I/O ở rìa) → `Checkout` vẫn pure.

### Builder cho test

```csharp
var order = OrderBuilder.AnOrder().WithLine("IP16-128", 1, 25_000_000m).Shipped().Build();
```

Test chỉ nói điều **quan trọng với nó**; phần còn lại có mặc định hợp lý. Builder đi qua **đúng các method thật** của domain
→ không thể dựng order mà domain từ chối (khác với gán field bằng reflection).

## 🛠️ Giải quyết

```powershell
cd labs/11-factories/start
dotnet test   # 11 đỏ — TODO ở Cart.cs, PriceList.cs, Customer.cs, tests/.../OrderBuilder.cs
```

### Bước 1 — `PriceList.PriceOf` và `Cart.Checkout`

Xem code ở 🔍. SKU không có trong bảng giá → `DomainException("... is no longer sold.")`.

### Bước 2 — `Customer`: constructor private

Đã có `Register` và `Reconstitute`; đổi constructor sang `private`. Test `An_aggregate_has_no_public_constructor` quét
`Order`, `Cart`, `Customer`.

### Bước 3 — `OrderBuilder.Build()`

`StartCheckout` → thêm dòng (hoặc một dòng mặc định) → đi qua các bước thật tới trạng thái yêu cầu:
`Cancel` hoặc `Place → ConfirmPayment(AmountDue) → Ship`.

### Bước 4 — Đọc use case `CheckoutCartHandler`

```csharp
var cart = await carts.GetForCustomerAsync(customerId, ct) ?? throw ...;
var prices = await catalog.GetCurrentPricesAsync(cart.Items.Select(i => i.Sku), ct);   // giá hôm nay
unpaidOrders.EnsureCustomerMayPlaceAnother(...);
var order = cart.Checkout(customer.Email, prices);                                      // factory
order.Place(pricing, customer.Tier, coupon, today);
```

So với `PlaceOrderCommand` (nhận `UnitPrice` từ request — chỉ để back-office tạo đơn thủ công): storefront giờ không bao giờ
tin giá từ client.

```powershell
dotnet test   # solution: 148 test xanh
```

## 💥 Break & Fix

1. Dev cần "tạo nhanh đơn hàng cho job import", thêm vào `Order`:
   ```csharp
   public Order() : base(OrderId.New()) { }
   ```
   và đổi `Status` thành `{ get; set; }`.
2. `dotnet test` → `An_aggregate_has_no_public_constructor(Order)` và `Order_state_can_only_change_through_its_methods` **đỏ**.
3. Hậu quả nếu lọt: `new Order { Status = OrderStatus.Paid }` — đơn đã thanh toán, **không có dòng nào**, không có khách.
4. **Fix:** job import dùng factory có tên (`Order.StartCheckout` + `AddLine` + …), hoặc một factory riêng
   `Order.ImportFromLegacy(...)` có luật import rõ ràng — không bao giờ `new` + setter.

## 🔭 Quan sát

- Đổi giá `APP-PRO2` trong `InMemoryCatalogPrices` sau khi đã thêm vào giỏ → order dùng giá **mới** (test
  `Checkout_prices_the_order_from_the_catalog_not_from_the_client`).
- Đếm số dòng của các test cũ cần "một đơn đã giao" (`OrderInvariantTests.Shipped()`) so với `OrderBuilder...Shipped().Build()`.
- Đặt breakpoint trong `Order.AddLine` rồi chạy test 21 sản phẩm: factory dừng ở invariant của Order, không phải của Cart.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Không aggregate nào có constructor public.
- [ ] Giải thích được khác biệt `Register` và `Reconstitute`.
- [ ] Giải thích được vì sao `Cart.Checkout` không xoá giỏ.

## 🎤 Góc phỏng vấn

<details><summary>1. Factory trong DDD dùng để làm gì? Khác constructor thế nào?</summary>

Đóng gói logic tạo phức tạp, đảm bảo aggregate hợp lệ ngay khi tạo, đặt tên theo UL (`StartCheckout`, `Register`). Constructor
không có tên nghiệp vụ, không trả về kiểu khác, khó diễn tả nhiều cách tạo; constructor dài dễ truyền nhầm tham số.
</details>

<details><summary>2. Reconstitution khác tạo mới thế nào?</summary>

Tạo mới: sinh Id, áp luật tạo mới, có thể phát event. Reconstitution: dựng lại object đã tồn tại từ storage, giữ Id, không áp
luật tạo mới, không phát event. ORM thường dùng constructor private/không tham số cho việc này.
</details>

<details><summary>3. Khi nào dùng factory method trên một aggregate để tạo aggregate khác?</summary>

Khi aggregate nguồn nắm dữ liệu/luật để sinh aggregate mới (`Cart.Checkout` → `Order`, `Forum.StartDiscussion` →
`Discussion`). Lưu ý: không sửa hai aggregate trong cùng transaction — phần cập nhật nguồn đi qua event.
</details>

<details><summary>4. Builder pattern dùng ở đâu trong dự án DDD?</summary>

Chủ yếu cho test data (Test Data Builder): test ngắn, chỉ nêu điều quan trọng, mặc định hợp lệ. Builder nên đi qua method domain
thật để không tạo object không hợp lệ. Trong production, builder hợp với object nhiều tham số tuỳ chọn.
</details>

<details><summary>5. Có nên nhận giá sản phẩm từ client khi tạo đơn không?</summary>

Không. Client chỉ gửi ý định (SKU, số lượng, coupon); giá lấy từ nguồn tin cậy (catalog/pricing) lúc checkout. Nhận giá từ client
là lỗ hổng sửa request.
</details>

**Mẫu STAR:**
> **S:** Constructor 12 tham số bị truyền nhầm; API nhận giá từ client; test dài dòng. **T:** Chuẩn hoá cách tạo aggregate.
> **A:** Factory method `Cart.Checkout` lấy giá từ catalog qua port; tách `Register`/`Reconstitute`; cấm constructor public bằng
> test; viết `OrderBuilder` đi qua method thật. **R:** Hết lỗ hổng giá; test ngắn còn 1 dòng; không thể tạo đơn sai.

## 📚 Đọc thêm

- [Factory Method — refactoring.guru](https://refactoring.guru/design-patterns/factory-method) — pattern GoF, ưu/nhược.
- [Builder — refactoring.guru](https://refactoring.guru/design-patterns/builder) — tạo từng bước, Director, telescoping constructor.
- [Design a microservice domain model — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-domain-model) — aggregate Order của eShop tạo qua constructor/method có kiểm soát.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Constructor public "để EF Core dùng" | Lo persistence | EF Core dùng được constructor private (Lab 16) |
| Factory xoá giỏ / trừ kho luôn | Sửa nhiều aggregate một transaction | Chỉ tạo aggregate mới; phần còn lại qua event |
| Factory tự kiểm tra lại mọi luật của Order | Trùng lặp luật | Gọi method công khai của Order — luật ở một chỗ |
| `Reconstitute` gửi mail chào mừng | Nhầm dựng lại với tạo mới | Event chỉ ở `Register` |
| Builder set field bằng reflection | Tạo được object không hợp lệ | Builder gọi method domain thật |
| Factory class cho mọi thứ | Over-engineering | Bắt đầu bằng static factory method; tách class khi cần |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
