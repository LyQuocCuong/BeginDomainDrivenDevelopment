# Lab 22 — Strategy & Smart Enum: "Phí ship theo hãng/vùng; hạng thành viên có quyền lợi riêng"

> Module 3 · ~3 giờ · Yêu cầu: Lab 21 · Jira: `TECH-198`

## 🎫 Ticket

> **SF-1801** · Người báo: **Quân (Logistics)** · Ưu tiên: **High**
>
> "Từ tháng sau ShopFlow giao qua 3 hãng. **EcoPost** (tiết kiệm, mọi vùng), **FastLane** (nhanh, Gold trở lên được giảm
> 50%) và **CityNow** (giao trong ngày, chỉ nội thành). Khách chọn hãng và vùng lúc checkout. Năm sau có thể thêm hãng nữa."

> **SF-1802** · Người báo: **Mai (Marketing)** · Ưu tiên: **Medium**
>
> "Ra mắt hạng **Platinum**: giảm 8%, luôn miễn phí ship tiết kiệm, điểm thưởng ×3. Gold giờ được điểm ×2."

**Nhiệm vụ:**
- Phí ship là một **Strategy** cho mỗi hãng, được chọn bằng **keyed services** trong DI.
- Hạng thành viên trở thành **Enumeration class** (smart enum) mang theo quyền lợi của chính nó.
- Không còn `switch` theo hãng hay theo hạng trong `PricingService`.

`start/` có 16 test đỏ.

## 🔍 Vì sao vấn đề này xảy ra

### `switch` theo một "loại" sẽ mọc ở khắp nơi

Đến hết Lab 21, hạng thành viên là `enum CustomerTier`, còn quyền lợi nằm rải rác ở nhiều nơi:

```csharp
// PricingService
private static (Money, string?) MemberDiscount(Money subtotal, CustomerTier tier) => tier switch
{
    CustomerTier.Gold => (subtotal * 0.05m, "Gold member 5%"),
    CustomerTier.Silver => (subtotal * 0.03m, "Silver member 3%"),
    _ => (Money.Zero(subtotal.Currency), null),
};
// Customer: điểm thưởng (chưa phân biệt hạng), PricingService: ngưỡng miễn phí ship 500.000 đ cho mọi hạng…
```

Thêm Platinum thì phải **tìm mọi `switch`** trên `CustomerTier`. Trình biên dịch không nhắc chỗ nào cả, vì nhánh `_ =>` đã nuốt
luôn giá trị mới: Platinum sẽ âm thầm được đối xử như Regular. Phí ship theo hãng cũng sẽ đi đúng con đường đó: một `switch`
cho phí, một cho số ngày giao, một cho vùng phục vụ, một cho danh sách hãng hợp lệ. **Bốn chỗ cho mỗi hãng mới.** Đó là vi phạm
**Open/Closed**: muốn thêm một hãng thì phải *sửa* code đang chạy, thay vì chỉ *thêm* code.

### Hai công cụ cho hai kiểu "nhiều loại"

| | **Enumeration class (smart enum)** | **Strategy** |
|---|---|---|
| Là gì | Một tập **đóng** các giá trị có tên, mỗi giá trị là một object mang **dữ liệu** và hành vi nhỏ | Một họ **thuật toán** hoán đổi được, cùng một interface, mỗi thuật toán một class |
| Trong ShopFlow | `MembershipTier.Gold.DiscountRate`, `.PointsMultiplier`, `.FreeStandardShippingFrom` | `IShippingFeeStrategy`: `EcoPostShipping`, `FastLaneShipping`, `CityNowShipping` |
| Được lưu xuống DB? | Có, bằng **Name** (`"Gold"`) | Không lưu object, chỉ lưu **mã** hãng nếu cần |
| Thêm giá trị mới | Một dòng `public static readonly …` | Một class mới + một dòng đăng ký DI |
| Cần dependency (HTTP, config…)? | Không nên. Nó là giá trị | Được: strategy là service, inject được |
| Ai chọn? | Dữ liệu (khách đang ở hạng nào) | Client hoặc factory (khách chọn hãng nào) |

### Strategy thuộc Domain hay Infrastructure?

- **Domain** nếu nó là **luật nghiệp vụ** đã thoả thuận (bảng giá với hãng, giảm 50% cho Gold): thuần, không I/O, test nhanh. Đó
  là trường hợp của lab này (`src/ShopFlow.Domain/Ordering/Shipping/`).
- **Infrastructure** nếu cần hỏi bên ngoài (gọi API báo giá của hãng). Khi đó Domain hoặc Application khai báo một **port**
  (`ICarrierRates`) và adapter trong Infrastructure cài đặt nó. Strategy trong Domain có thể gọi port qua tham số, hoặc chính
  adapter trở thành strategy, tuỳ phần luật còn lại nhiều hay ít.
- **Factory** chọn strategy theo mã (`ShippingCarriers`) nằm ở **Application**, vì nó dùng container DI.

## 🛠️ Giải quyết

```powershell
cd labs/22-strategy-smart-enum/start
dotnet test   # 16 đỏ
```

### Bước 1 — Enumeration class tự viết (`src/ShopFlow.Domain/Common/Enumeration.cs`, đã có sẵn)

```csharp
public abstract class Enumeration<TSelf> : IEquatable<TSelf>, IComparable<TSelf> where TSelf : Enumeration<TSelf>
{
    public int Value { get; }      // thứ hạng: dùng cho so sánh, Equals
    public string Name { get; }    // thứ được lưu và hiển thị
    public static IReadOnlyList<TSelf> All { get; }          // reflection trên các field public static
    public static TSelf FromName(string name);               // không tồn tại → ArgumentException
    public static bool TryFromName(string? name, out TSelf value);
    // ==, !=, <, >, <=, >= theo Value
}
```

Khoảng 60 dòng, không cần package. Mỗi giá trị chỉ có **một instance**: `FromName("gold")` trả về đúng object
`MembershipTier.Gold`.

### Bước 2 — Thêm Platinum (`src/ShopFlow.Domain/Customers/MembershipTier.cs`)

```csharp
public static readonly MembershipTier Gold = new(2, nameof(Gold), discountRate: 0.05m, freeShippingFrom: 500_000m, pointsMultiplier: 2);
public static readonly MembershipTier Platinum = new(3, nameof(Platinum), discountRate: 0.08m, freeShippingFrom: 0m, pointsMultiplier: 3);
```

Sau đó cho `Customer.EarnPointsFor` nhân với `Tier.PointsMultiplier`.

### Bước 3 — Bỏ `switch` trong `PricingService`

```csharp
var (discount, reason) = tier.HasDiscount
    ? (subtotal * tier.DiscountRate, tier.DiscountLabel)          // "Gold member 5%"
    : (Money.Zero(subtotal.Currency), (string?)null);
// …
delivery ??= Delivery.Standard;                                    // EcoPost, nội thành — như trước Lab 22
var shipping = delivery.Carrier.Quote(new ShippingRequest(subtotal - discount, delivery.Zone, tier));
```

`PricingService` không còn biết có những hạng nào hay những hãng nào. Nó chỉ hỏi **giá trị** (tier) và **strategy** (carrier).
`Order.Place(…, delivery)` nhận thêm tham số tuỳ chọn, nên mọi lời gọi cũ vẫn chạy và cho cùng kết quả.

### Bước 4 — Viết hai strategy còn thiếu (`src/ShopFlow.Domain/Ordering/Shipping/Carriers.cs`)

```csharp
public sealed class CityNowShipping : IShippingFeeStrategy
{
    public const string Code = "citynow";
    public string Carrier => Code;

    public Result<ShippingQuote> Quote(ShippingRequest request) =>
        request.Zone == ShippingZone.Urban
            ? new ShippingQuote(Code, Money.Vnd(70_000m), DeliveryDays: 0)
            : ShippingErrors.ZoneNotServed(Code, request.Zone);      // từ chối có chủ đích → Result, không exception
}
```

`FastLaneShipping` dùng **thứ tự** của smart enum: `if (request.Tier >= MembershipTier.Gold) fee *= 0.5m;`.

### Bước 5 — Đăng ký bằng keyed services và chọn bằng factory

```csharp
// Application/DependencyInjection.cs
services.AddKeyedSingleton<IShippingFeeStrategy, EcoPostShipping>(EcoPostShipping.Code);
services.AddKeyedSingleton<IShippingFeeStrategy, FastLaneShipping>(FastLaneShipping.Code);
services.AddKeyedSingleton<IShippingFeeStrategy, CityNowShipping>(CityNowShipping.Code);
services.AddSingleton<ShippingCarriers>();

// Application/Ordering/ShippingCarriers.cs: nơi DUY NHẤT biết cách tìm một hãng
var strategy = services.GetKeyedService<IShippingFeeStrategy>(code);
if (strategy is null) return ShippingErrors.UnknownCarrier(code);   // 400 shipping.unknown_carrier
```

`CheckoutCartCommand` và `POST /api/v1/customers/{id}/checkout` nhận thêm `Carrier` và `Zone` (cả hai tuỳ chọn, không phân
biệt hoa thường). Validator chỉ chấp nhận các vùng có thật (`"Moon"` hay `"7"` đều bị từ chối).

### Bước 6 — Persistence: không cần migration

```csharp
customer.Property(c => c.Tier)
    .HasConversion(tier => tier.Name, name => MembershipTier.FromName(name))
    .HasMaxLength(20);
```

Cột vẫn là `varchar(20)` chứa `"Regular"`, `"Gold"`… giống hệt khi còn là enum. `dotnet ef migrations
has-pending-model-changes` báo không có thay đổi nào.

```powershell
dotnet test   # solution: 370 xanh (27 test integration cần Docker)
```

## ⚖️ So sánh phương án

| | (1) `enum` + `switch` | (2) Strategy + Factory (keyed DI) ✅ hãng | (3) Enumeration class ✅ hạng | (4) Ardalis.SmartEnum |
|---|---|---|---|---|
| Thêm một loại mới | Sửa **mọi** `switch` (ở đây là 4) | Thêm 1 class + 1 dòng DI | Thêm 1 dòng | Thêm 1 dòng |
| Quên một chỗ thì sao | Nhánh `_` âm thầm nuốt / exception lúc chạy | Convention test chỉ đích danh hãng chưa đăng ký | Không có chỗ nào để quên | Như (3) |
| Dữ liệu đi kèm (tỉ lệ, ngưỡng) | Rải trong các `switch` | Trong class strategy | ✅ Trên chính giá trị | ✅ |
| Hành vi lớn, cần dependency | ❌ | ✅ Strategy là service, inject được | ❌ (giữ nó là giá trị) | ❌ |
| Lưu xuống DB | Tên hoặc số | Chỉ lưu mã | Tên (`HasConversion`) | Tên/giá trị, có package EF Core riêng |
| Dùng trong `switch` / attribute | ✅ (hằng số) | — | ❌ không phải hằng số (test dùng `FromName("Gold")`) | ❌ |
| Giá trị "lạ" | `(Tier)42` vẫn compile và lưu được | `null` → lỗi `unknown_carrier` | `FromName` ném lỗi, `TryFromName` trả `false` | `SmartEnumNotFoundException` |
| Dependency | Không | Không (DI có sẵn) | Không (~60 dòng tự viết) | Package. **9.0.0 là bản MIT cuối**, các bản sau chuyển sang license thương mại |

**Khi nào chọn cách nào:**
- **enum** khi đó chỉ là một **nhãn** của tập đóng, không có luật nào gắn vào (ví dụ `ShippingZone`). Microsoft cũng nói enum
  vẫn ổn khi cần sự đơn giản.
- **Enumeration class** khi mỗi giá trị mang **dữ liệu nghiệp vụ** hoặc hành vi nhỏ, tập giá trị do chính domain quản lý, và cần
  lưu hoặc truyền bằng tên. Ví dụ: hạng thành viên, phương thức thanh toán, mức VAT.
- **Strategy** khi mỗi loại là một **thuật toán** có thể lớn dần, cần dependency, hoặc có thể đến từ plugin hay cấu hình. Khách
  hoặc hệ thống chọn lúc chạy. Ví dụ: hãng vận chuyển, cổng thanh toán, cách tính thuế theo quốc gia.
- **Kết hợp** như lab này: strategy (hãng) đọc smart enum (`request.Tier >= MembershipTier.Gold`). Mỗi pattern giữ đúng việc của
  nó.
- Khi chỉ có 2 thuật toán ít thay đổi, một lambda (`Func<ShippingRequest, Money>`) hoặc một `if` là đủ. Đừng dựng Strategy cho có.

**Factory: keyed services hay dictionary?** Lab dùng keyed services (.NET 8+), đúng như spec. Một cách khác cũng tốt là
đăng ký `IEnumerable<IShippingFeeStrategy>` (không key) rồi dựng `Dictionary` theo `Carrier`. Cách này không cần
`IServiceProvider`, và liệt kê được tất cả các hãng (ví dụ cho dropdown). Lưu ý: từ .NET 10, gọi `GetKeyedService(KeyedService.AnyKey)`
(số ít) sẽ ném `InvalidOperationException`.

## 💥 Break & Fix

**Kịch bản 1 (cách 1, `switch`):** trong `tests/…/Shipping/ShippingModels.cs`, `SwitchShipping` là thiết kế trước Lab 22. Giả sử
CityNow vừa được thêm vào nhưng quên sửa `switch` thứ tư (`Days`): xoá dòng `"citynow" => 0,`. Chạy `dotnet test` thì contract
test `switch` đỏ với `ArgumentOutOfRangeException (Parameter 'carrier')`, và chỉ lộ ra **lúc chạy**, khi có khách chọn CityNow.
Ba `switch` kia đã sửa đúng cũng không cứu được.

**Kịch bản 2 (cách 2, Strategy):** thêm hãng `BulkyGoShipping` (hàng cồng kềnh, 150.000 đ) vào Domain nhưng **quên đăng ký DI**.
Kết quả là **2 test đỏ**, và cả hai đều nói rõ phải làm gì:
- `CarrierRegistrationTests…`: `carrier 'bulkygo' is not registered in AddApplication()`;
- `The_rate_card_covers_every_carrier_of_the_domain`: Logistics chưa duyệt bảng giá cho hãng mới.

**Fix:** một dòng `AddKeyedSingleton` và một dòng trong bảng giá. Không đụng tới `PricingService` hay các hãng khác. Đó chính là
Open/Closed: code cũ **đóng** với sửa đổi, **mở** với mở rộng, và có test giữ lời hứa đó.

## 🔭 Quan sát

- `ShippingFeeContractTests` chạy **cùng một bảng giá** (14 dòng, gồm cả các trường hợp bị từ chối) cho cả hai thiết kế. Đây là
  cùng kỹ thuật với contract test 110 cặp của Lab 21.
- `MembershipTierTests.An_unknown_name_is_refused_not_turned_into_a_number`: so với enum, nơi `(CustomerTier)42` vẫn chạy được.
- `ObjectGraph` (Lab 09) giờ bỏ qua các giá trị smart enum: chúng là object static dùng chung, không phải dữ liệu được load cùng
  aggregate.
- Gọi API: `POST /api/v1/customers/{id}/checkout` với body `{"carrier":"pigeon"}` trả về `400 application/problem+json`, `code` =
  `shipping.unknown_carrier`.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Trong `PricingService` không còn `switch` theo hạng hay hãng.
- [ ] Giải thích được vì sao hạng thành viên là smart enum còn hãng vận chuyển là Strategy.
- [ ] Nói được Strategy nên đặt ở Domain hay Infrastructure trong từng tình huống.

## 🎤 Góc phỏng vấn

<details><summary>1. Strategy pattern là gì? Ví dụ thực tế?</summary>

Một họ thuật toán, mỗi thuật toán một class cùng interface, nên hoán đổi được lúc chạy. Context chỉ biết interface, còn client
hoặc factory chọn strategy cụ thể. Ví dụ: tính phí ship theo hãng, cổng thanh toán, thuế theo quốc gia. Lợi ích: Open/Closed,
test từng thuật toán riêng.
</details>

<details><summary>2. Smart enum (Enumeration class) khác enum thế nào? Khi nào dùng?</summary>

Enum chỉ là một số nguyên có tên. Enumeration class là object, nên mang được dữ liệu và hành vi (`Gold.DiscountRate`), có danh
sách đóng (`All`), parse an toàn (`FromName`), và so sánh theo thứ hạng. Dùng khi giá trị có luật nghiệp vụ đi kèm. Nhược điểm:
không dùng được trong `switch` hằng số hay attribute, và cần cấu hình chuyển đổi khi lưu bằng EF Core.
</details>

<details><summary>3. Smart enum và Strategy: chọn cái nào?</summary>

Smart enum cho một **tập giá trị đóng** có dữ liệu, được lưu bằng tên, không có dependency. Strategy cho **thuật toán** có thể lớn,
cần inject service, và mở để thêm loại mới. Hai cái kết hợp được: strategy đọc smart enum.
</details>

<details><summary>4. Bạn chọn strategy lúc chạy thế nào trong .NET?</summary>

Dùng factory. Có thể dùng keyed services (`AddKeyedSingleton<I, T>(key)` + `GetKeyedService` hoặc `[FromKeyedServices]`), hoặc
inject `IEnumerable<I>` rồi dựng dictionary theo mã. Mã lạ trả về `Result` lỗi (400), không ném exception. Thêm một convention
test để chắc chắn mọi strategy đều đã được đăng ký.
</details>

<details><summary>5. Lưu một smart enum bằng EF Core thế nào?</summary>

Dùng `HasConversion(t => t.Name, s => T.FromName(s))`. Lưu bằng tên (dễ đọc, không lệ thuộc thứ tự), độ dài cột giới hạn. Nếu
chuyển từ enum lưu dạng string thì không cần migration.
</details>

**Mẫu STAR:**
> **S:** Thêm 3 hãng ship và hạng Platinum. Code cũ `switch` theo hạng ở nhiều nơi, Platinum sẽ âm thầm thành Regular. **T:** Thêm
> loại mới mà không sửa code đang chạy. **A:** Hạng thành viên thành Enumeration class mang quyền lợi. Mỗi hãng một Strategy trong
> Domain, chọn bằng keyed DI qua một factory. Contract test bảng giá cho mọi thiết kế, cộng convention test bắt strategy chưa đăng
> ký. **R:** `PricingService` hết `switch`. Thêm hãng = 1 class + 1 dòng DI. Không cần migration.

## 📚 Đọc thêm

- ⭐ [Strategy — Refactoring.Guru](https://refactoring.guru/design-patterns/strategy)
- ⭐ [Use enumeration classes instead of enum types — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/enumeration-classes-over-enum-types)
- [Ardalis.SmartEnum (GitHub)](https://github.com/ardalis/SmartEnum) — tham khảo API. Lab không dùng package này vì các bản sau 9.0.0 chuyển sang license thương mại.
- [Dependency injection — Keyed services (Microsoft Learn)](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview)

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `CS1736: Default parameter value … must be a compile-time constant` | `MembershipTier tier = MembershipTier.Regular` | `MembershipTier? tier = null` rồi `tier ?? MembershipTier.Regular` |
| `CS0182` trong `[InlineData(MembershipTier.Gold)]` | Attribute chỉ nhận hằng số | Truyền tên `"Gold"` rồi `FromName` |
| `switch` trên smart enum không compile | Không phải hằng số | Đưa hành vi lên giá trị, hoặc dùng `when`/`==` |
| `ArgumentException: 'Diamond' is not a MembershipTier` khi đọc DB | Dữ liệu cũ hoặc tay ai sửa | Migration dữ liệu; `FromName` cố ý ném lỗi (đó là bug, không phải input người dùng) |
| `GetKeyedService` trả `null` | Quên `AddKeyed…` hoặc sai key (hoa/thường) | Chuẩn hoá key; convention test |
| Đếm object của aggregate tăng vọt | Tính cả giá trị static của smart enum | Bỏ qua chúng (xem `ObjectGraph`) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
