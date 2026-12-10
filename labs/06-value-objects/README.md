# Lab 06 — Value Objects: "Tổng tiền lệch vài đồng, nhầm VND với USD"

> Module 1 · ~3 giờ · Yêu cầu: Lab 05 · Jira: `TECH-182`

## 🎫 Ticket

> **SF-1102** · Người báo: **Mai (Kế toán)** + **Support** · Ưu tiên: **High**
>
> "Đối soát tháng 11 lệch: có đơn tổng `24.999.999,6 đ` — tiền Việt làm gì có số lẻ? Có đơn hàng mẫu do đối tác nhập giá
> `199` (USD) vào đơn VND, hệ thống cứ thế cộng `25.000.000 + 199`. Còn Support kể: khách đặt `ip16-128` hai lần thành
> hai dòng riêng, và có người đặt số lượng `-2` được trả tiền ngược."

**Nhiệm vụ:** thay `decimal`/`string`/`int` "trần trụi" trong `Order` bằng **Value Object**: `Money` (+ `Currency`),
`Quantity`, `Sku`, `Email`, `Address`. 38 test đỏ ở `start/` phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Primitive obsession

```csharp
// Lab 05 — mọi khái niệm nghiệp vụ là kiểu nguyên thuỷ
public void AddLine(string sku, int quantity, decimal unitPrice)
public void ConfirmPayment(decimal amountReceived)
```

- `decimal` không biết **tiền tệ** → cộng VND với USD không ai cản.
- `decimal` không biết **đơn vị nhỏ nhất** → VND có số lẻ.
- `int` cho phép `-2`; `string` cho phép `""` và `"ip16-128" != "IP16-128"`.
- Mỗi chỗ dùng phải tự validate → quên một chỗ là bug. Luật bị rải khắp nơi.

### Value Object là gì

Khái niệm được mô tả **chỉ bằng giá trị** của nó, không có danh tính. Tờ 500.000 đ trong ví bạn và của tôi "như nhau"; còn
đơn hàng `#1001` và `#1002` dù y hệt nội dung vẫn là hai đơn khác nhau (đó là Entity — Lab 07).

| Đặc điểm | Ý nghĩa | Trong code |
|---|---|---|
| **Không identity** | Hai VO cùng giá trị là **bằng nhau** | override `Equals`/`GetHashCode` (record tự làm) |
| **Bất biến (immutable)** | Muốn đổi → tạo VO mới | không setter, kể cả `init` |
| **Tự validate (always valid)** | Đã tạo được là hợp lệ | kiểm tra trong constructor, ném `DomainException` |
| **Hành vi không side-effect** | `Add`, `Multiply`, `WithStreet` trả về **object mới** | không sửa `this` |
| **Gói khái niệm của UL** | `Money` = số tiền + tiền tệ + luật làm tròn | method mang tên nghiệp vụ |

### Vì sao phải bất biến — bug "aliasing"

```csharp
// Nếu Money có setter:
var standardShipping = Money.Vnd(30_000);
orderA.ShippingFee = standardShipping;
orderB.ShippingFee = standardShipping;      // cùng MỘT object
orderA.ShippingFee.Amount = 0;              // miễn ship cho A...
// ...B cũng được miễn ship! Hai đơn dùng chung tham chiếu.
```

Với VO bất biến, "đổi" nghĩa là **gán object mới** — không ai bị ảnh hưởng theo.

### `record` hay base class `ValueObject`?

| | `sealed record` (Money, Quantity, Sku, Email, Currency) | `ValueObject` base class (Address) |
|---|---|---|
| Equality | Compiler sinh: **mọi** field, so sánh mặc định | Bạn chọn `GetEqualityComponents()` |
| Bỏ qua field / so không phân biệt hoa-thường | Phải tự override `Equals` | Dễ: không `yield` field đó, `ToUpperInvariant()` |
| Collection bên trong | So **tham chiếu** của list (bẫy!) | Tự so từng phần tử |
| Ít code | ✅ | Nhiều hơn |
| `with` expression | Có — nguy hiểm nếu property là `init` (bỏ qua validate) | Không có |

Quy ước của ShopFlow: dùng `record` với **get-only property + constructor validate**; dùng `ValueObject` khi cần kiểm soát
equality (ví dụ `Address` bỏ qua `Note` cho shipper, không phân biệt hoa-thường).

> Vì sao `Quantity` là `record` **class** chứ không phải `readonly record struct`? Vì `default(Quantity)` của struct có
> `Value = 0` mà **không chạy constructor** → lọt qua validate. Struct hợp với VO không có trạng thái "không hợp lệ" (ví dụ
> ID ở Lab 07).

## 🛠️ Giải quyết

Code: [`start/`](start) · đáp án: [`solution/`](solution).

```powershell
cd labs/06-value-objects/start
dotnet test   # 38 đỏ — tìm "TODO Lab 06"
```

### Bước 1 — `Money` + `Currency`

```csharp
public sealed record Money : IComparable<Money>
{
    public Money(decimal amount, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);
        var rounded = Math.Round(amount, currency.DecimalPlaces, MidpointRounding.AwayFromZero); // VND: 0 số lẻ
        if (rounded < 0) throw new DomainException("Money cannot be negative.");
        Amount = rounded;
        Currency = currency;
    }

    public decimal Amount { get; }      // get-only: `with { Amount = -5 }` không lách được validate
    public Currency Currency { get; }

    public Money Add(Money other) { EnsureSameCurrency(other); return new Money(Amount + other.Amount, Currency); }
    public static Money operator +(Money left, Money right) => left.Add(right);
    // Subtract, Multiply, CompareTo, >, <, ...
}
```

`Currency` là record với hai instance `Vnd` (0 số lẻ) và `Usd` (2 số lẻ), `FromCode("vnd")` không phân biệt hoa-thường.

> `Math.Round` mặc định là **banker's rounding** (`MidpointRounding.ToEven`: 2,5 → 2). Kế toán VN thường làm tròn
> "nửa lên" → chỉ rõ `AwayFromZero`.

### Bước 2 — `Quantity`, `Sku`, `Email`

Mỗi cái: chuẩn hoá (trim, upper/lower), validate (1..999; regex), get-only `Value`. Dùng `[GeneratedRegex]` (regex sinh lúc
biên dịch, không tốn chi phí khởi tạo).

### Bước 3 — `ValueObject` base + `Address`

```csharp
protected override IEnumerable<object?> GetEqualityComponents()
{
    yield return Street.ToUpperInvariant();
    yield return Ward.ToUpperInvariant();
    yield return District.ToUpperInvariant();
    yield return City.ToUpperInvariant();
    // Note không có ở đây: "gọi trước khi giao" không làm địa chỉ khác đi
}

public Address WithStreet(string street) => new(street, Ward, District, City, Note); // trả object MỚI
```

### Bước 4 — `Order` nói bằng ngôn ngữ nghiệp vụ

```csharp
public void AddLine(Sku sku, Quantity quantity, Money unitPrice)
{
    // ...guard Draft, guard currency
    var index = _lines.FindIndex(l => l.Sku == sku);       // "ip16-128" == "IP16-128"
    if (index < 0) { _lines.Add(new OrderLine(sku, quantity, unitPrice)); return; }
    _lines[index] = _lines[index].Increase(quantity);       // OrderLine cũng là VO → thay, không sửa
}

public Money TotalAmount => _lines.Aggregate(Money.Zero(Currency), (total, line) => total + line.LineTotal);
```

### Bước 5 — Biên giới: Application chuyển primitive → VO

`PlaceOrderCommand` vẫn là `string`/`int`/`decimal` (đó là hình dạng JSON). Handler tạo `new Email(...)`, `new Sku(...)`,
`Money.Vnd(...)` — input sai bị chặn **ngay ở biên**, trước khi chạm vào nghiệp vụ.

```powershell
dotnet test   # solution: 67 test xanh
```

`ValueObjectConventionTests` quét mọi kiểu trong `ShopFlow.Domain.SharedKernel`: không setter (kể cả `init`), có override
`Equals`, không phải struct.

## 💥 Break & Fix

1. Một dev muốn "giảm giá tại chỗ" cho nhanh:
   ```csharp
   public decimal Amount { get; set; }   // trong Money
   // ở đâu đó: order.Lines[0].UnitPrice.Amount -= 100_000;
   ```
2. `dotnet test` → `A_value_object_has_no_setters(Money)` **đỏ**. Thử cả `{ get; init; }` → vẫn đỏ: `money with
   { Amount = -5 }` tạo được tiền âm mà không qua constructor.
3. Hậu quả thật nếu không có test: bug aliasing ở 🔍 — mọi dòng/đơn đang dùng chung instance đó đổi theo.
4. **Fix:** trả về get-only. Giảm giá = tạo `Money` mới (`price - discount`), và là luật của Pricing (Lab 10).

## 🔭 Quan sát

- `Money.Vnd(10_000.6m)` → `10.001 VND`; `new Money(19.999m, Currency.Usd)` → `20.00 USD`.
- `ReferenceEquals(new Sku("a-1"), new Sku("A-1"))` là `false` nhưng `==` là `true`: hai object, một giá trị.
- Đặt breakpoint ở `PlaceOrderHandler` rồi gửi `quantity: 0` qua `ShopFlow.Api.http` → lỗi xuất phát từ constructor
  `Quantity`, `Order` chưa hề được gọi.
- Xem IL/decompile của `Money` (Rider/ILSpy): compiler đã sinh `Equals`, `GetHashCode`, `==`, `!=`, `<Clone>$`.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Không còn `decimal`/`int`/`string` nghiệp vụ trong chữ ký method của `Order`.
- [ ] Giải thích được vì sao `Money` không có `init`, vì sao `Quantity` không là struct.
- [ ] Chỉ ra được 2 trường hợp nên dùng base class `ValueObject` thay vì `record`.

## 🎤 Góc phỏng vấn

<details><summary>1. Value Object khác Entity thế nào? Cho ví dụ cùng một khái niệm có thể là cả hai.</summary>

VO định nghĩa bởi giá trị, bất biến, thay thế được; Entity có danh tính xuyên suốt vòng đời. `Address` là VO trong đơn
hàng (chỉ cần giá trị để giao), nhưng là Entity trong hệ thống quản lý bưu cục (cần theo dõi từng địa chỉ, đổi tên đường
vẫn là "nó"). Phụ thuộc Bounded Context.
</details>

<details><summary>2. Vì sao Value Object phải bất biến?</summary>

Tránh bug aliasing (nhiều chỗ chia sẻ một instance), an toàn khi dùng làm key của `Dictionary`/`HashSet` (hash không đổi),
thread-safe, dễ suy luận; validate một lần ở constructor là đủ.
</details>

<details><summary>3. Primitive obsession là gì, sửa thế nào?</summary>

Dùng kiểu nguyên thuỷ cho khái niệm nghiệp vụ (`decimal` cho tiền, `string` cho email) → luật validate/tính toán rải rác,
dễ truyền nhầm. Sửa bằng VO gói giá trị + luật: `Money`, `Email`.
</details>

<details><summary>4. Dùng C# record làm Value Object có bẫy gì?</summary>

`init`/positional property cho phép `with` bỏ qua validate; collection bên trong so bằng tham chiếu; mọi field đều tham gia
equality; `record struct` có `default` không qua constructor. Cách tránh: get-only property + constructor validate, hoặc base
class `ValueObject` với `GetEqualityComponents()`.
</details>

<details><summary>5. Lưu Value Object vào database thế nào?</summary>

EF Core: owned entity type (`OwnsOne`) hoặc complex property — cột nằm trong bảng của chủ (`Address_Street`...); VO một
giá trị dùng value converter. Không cần bảng/Id riêng (Lab 16).
</details>

**Mẫu STAR:**
> **S:** Đối soát lệch vì tiền VND có số lẻ, có đơn cộng lẫn USD. **T:** Chặn tận gốc thay vì vá từng chỗ. **A:** Đưa
> `Money` (amount + currency, làm tròn theo đơn vị nhỏ nhất, cấm cộng khác tiền tệ), `Quantity`, `Sku`, `Email` vào domain;
> convention test bắt buộc VO bất biến. **R:** Lỗi bị chặn ở constructor; cả nhóm bug "nhập sai dữ liệu" biến mất, test
> nghiệp vụ đọc như câu nói của kế toán.

## 📚 Đọc thêm

- ⭐ [Value Object — Martin Fowler](https://martinfowler.com/bliki/ValueObject.html) — định nghĩa, bug aliasing, vì sao bất biến.
- ⭐ [Value Object: a better implementation — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/value-object-better-implementation/) — `GetEqualityComponents()`.
- ⭐ [Implement value objects — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/implement-value-objects) — base class `ValueObject`, EF Core owned types.
- [Evans Classification — Martin Fowler](https://martinfowler.com/bliki/EvansClassification.html) — Entity / Value Object / Service.
- [Records — C# reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/record) — value equality, `with`, bất biến nông.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| `Money` positional record `record Money(decimal Amount, Currency Currency)` | Property `init` → `with` lách validate | Constructor tường minh + get-only |
| `Math.Round(2.5m)` ra `2` | Banker's rounding mặc định | `MidpointRounding.AwayFromZero` |
| Record chứa `List<T>` so sánh sai | Record so list bằng tham chiếu | `ValueObject` base, `yield` từng phần tử, hoặc `ImmutableArray` + so tuần tự |
| `Quantity` là `struct` → `new Quantity[3]` toàn số 0 | `default` không chạy constructor | Dùng record class |
| Validate lại ở Application "cho chắc" | Không tin VO | VO đã always-valid; Application chỉ chuyển đổi |
| Tạo `Money` từ `double` | `double` sai số nhị phân (0.1 + 0.2) | Luôn `decimal` |
| VO cho mọi thứ, kể cả thứ có vòng đời | Nhầm VO với Entity | Có cần theo dõi "nó" qua thời gian? → Entity (Lab 07) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
