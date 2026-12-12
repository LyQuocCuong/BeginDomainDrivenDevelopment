# Lab 24 — Chain of Responsibility: "Nhiều khuyến mãi chồng nhau, thứ tự & trần giảm giá"

> Module 3 · ~3 giờ · Yêu cầu: Lab 23 · Jira: `TECH-200`

## 🎫 Ticket

> **SF-2401** · Người báo: **Mai (Marketing)** · Ưu tiên: **High**
>
> "Từ 12.12 khách được **cộng dồn**: giảm theo hạng + **một** chương trình khuyến mãi + coupon. Một đơn được dùng tối đa
> **một coupon %** và **một coupon trừ tiền** (ví dụ `GIAM100K`: trừ 100.000 đ cho đơn từ 800.000 đ). Tháng sau còn có
> "flash coupon" **độc quyền**: đã dùng nó thì không được chồng thêm gì nữa."

> **Bình luận của anh Nam (Kế toán):** "Thứ tự áp phải **cố định** thì hoá đơn mới khớp: các mức % trước (hạng → khuyến mãi →
> coupon %), mỗi mức tính trên **phần còn lại**, rồi mới trừ tiền. Tổng giảm **không quá 50%** giá trị hàng, và hoá đơn vẫn phải ghi
> từng dòng giảm."

**Nhiệm vụ:**
- Viết luật giảm giá thành **Chain of Responsibility**: mỗi loại giảm giá là một handler, thứ tự nằm ở **một** chỗ
  (`DiscountChain.Standard`).
- So sánh với **Pipeline** và **rules engine tự viết** bằng một bảng contract chung.
- Ghi luật "thứ tự áp" vào Ubiquitous Language (`docs/glossary.md`: *Discount Order*, *Discount Cap*).

`start/` có **17 test đỏ** (1 test integration cần Docker).

## 🔍 Vì sao vấn đề này xảy ra

### Đến Lab 23: "lấy mức tốt nhất" nằm gọn trong một hàm

`PricingService` cũ so ba ứng viên (hạng, coupon, khuyến mãi) rồi giữ mức lớn nhất. Khi cho **cộng dồn**, câu hỏi thay đổi hẳn:

1. **Thứ tự** nào? 5% rồi 10% trên phần còn lại (14,5%) khác với 15% trên giá gốc.
2. Trừ 100.000 đ **trước** hay **sau** các mức %? Kết quả khác nhau (ví dụ dưới).
3. **Ai** được dừng mọi thứ? Ví dụ coupon hết hạn thì cả đơn bị từ chối, không giảm "một nửa".
4. **Trần** 50% áp ở đâu? Phải áp ở cuối, sau khi đã thấy mọi khoản giảm.

Nếu nhồi cả bốn câu hỏi vào một hàm `if/else`, hàm sẽ dài thêm mỗi khi Marketing nghĩ ra chương trình mới, và thứ tự bị ẩn trong
cách viết code.

### Thứ tự là **luật nghiệp vụ**, không phải chi tiết cài đặt

Đơn 1.000.000 đ của khách Gold (đã mua trước đó), có WELCOME-VIP, coupon `WELCOME10` (10%) và `GIAM100K`:

| Bước | % trước, trừ tiền sau ✅ | Trừ tiền trước |
|---|---|---|
| Gold 5% | −50.000 → 950.000 | −50.000 → 950.000 |
| WELCOME-VIP 10% | −95.000 → 855.000 | −95.000 → 855.000 |
| Bước 3 | WELCOME10 10%: −85.500 → 769.500 | GIAM100K: −100.000 → 755.000 |
| Bước 4 | GIAM100K: −100.000 → **669.500** | WELCOME10 10%: −75.500 → **679.500** |
| Tổng giảm | **330.500** | **320.500** |

Chênh 10.000 đ một đơn. Nhân với 50.000 đơn của dịp 12.12, kế toán sẽ không đối soát được với hoá đơn. Vì vậy thứ tự phải có
**tên** trong Ubiquitous Language (*Discount Order*), nằm ở **một** chỗ trong code, và có **test chốt từng con số**.

### Ba cách tổ chức một dãy bước

| | Chain of Responsibility | Pipeline | Rules engine |
|---|---|---|---|
| Ai quyết định bước tiếp theo | **Chính handler** (gọi `Next` hoặc không) | Vòng lặp: mọi bước đều chạy | Engine, theo **priority** và cờ **stop** |
| Thứ tự nằm ở | Thứ tự **link** các handler | Thứ tự trong **danh sách** | **Con số** priority |
| Dừng giữa chừng | ✅ tự nhiên (không gọi `Next`) | Chỉ khi thất bại | `StopAfter` |
| Ví dụ quen thuộc | Middleware ASP.NET Core (`next()`, short-circuit) | Vòng `foreach` qua danh sách bước (ETL, xử lý ảnh) | Drools, NRules, bảng luật trong DB |

```mermaid
flowchart LR
    R[DiscountRequest] --> C[CouponRules]
    C -- "lỗi → dừng" --> X[(Result.Failure)]
    C -- Next --> M[MemberDiscount] -- Next --> P[PromotionDiscount] -- Next --> PC[PercentCouponDiscount]
    PC -- Next --> AC[AmountCouponDiscount] -- Next --> CAP[DiscountCap 50%] --> S[(DiscountState)]
```

## 🛠️ Giải quyết

### Bước 1: Coupon có hai loại (`Domain/Ordering/Pricing/Coupon.cs`)

```csharp
public enum CouponKind { PercentOff, AmountOff }

new Coupon("WELCOME10", 10m, Money.Vnd(200_000m), validUntil);                          // như cũ: giảm %
Coupon.AmountOffCoupon("GIAM100K", Money.Vnd(100_000m), Money.Vnd(800_000m), validUntil);  // mới: trừ tiền
```

`CouponKind` là `enum` chứ không phải smart enum, vì nó chỉ là một **nhãn** để nhóm coupon (đúng tiêu chí của Lab 22).

### Bước 2: Trạng thái bất biến được chuyền tay (`Discounts/DiscountChain.cs`)

```csharp
public sealed record DiscountState(Money Subtotal, Money Discount, IReadOnlyList<AppliedDiscount> Applied, Money? CappedFrom = null)
{
    public Money Remaining => Subtotal - Discount;              // % tính trên phần CÒN LẠI
    public DiscountState Add(string reason, Money amount)       // không bao giờ giảm quá phần còn lại
    public DiscountState CapAt(Money maximum)                    // nhớ CappedFrom: hoá đơn vẫn ghi đủ từng dòng
    public string? Reason(decimal capRate)                       // "Gold member 5% + Promotion WELCOME-VIP + Coupon GIAM100K"
}
```

Mỗi bước trả về một state **mới**, nên không handler nào sửa được điều handler trước đã quyết, và test có thể xem state sau từng
bước (`DiscountChainTests` dùng một handler `Spy`).

### Bước 3: Handler và chuỗi

```csharp
public abstract class DiscountHandler
{
    public abstract Result<DiscountState> Handle(DiscountRequest request, DiscountState state);
    protected Result<DiscountState> Next(DiscountRequest request, DiscountState state) =>
        _next is null ? state : _next.Handle(request, state);
}

public sealed class CouponRules : DiscountHandler        // có thể DỪNG chuỗi
{
    public override Result<DiscountState> Handle(DiscountRequest request, DiscountState state)
    {
        foreach (var coupon in request.Coupons) { /* hết hạn, chưa đủ tối thiểu → return lỗi */ }
        var twice = request.Coupons.GroupBy(c => c.Kind).FirstOrDefault(kind => kind.Count() > 1);
        if (twice is not null) return OrderErrors.CouponsOfSameKind(twice.Key);   // coupon.same_kind
        return Next(request, state);
    }
}

public static class DiscountChain
{
    public static readonly DiscountHandler Standard = Of(
        new CouponRules(), new MemberDiscount(), new PromotionDiscount(),
        new PercentCouponDiscount(), new AmountCouponDiscount(), new DiscountCap(MaximumDiscountRate));
}
```

- **Mỗi handler tự quyết** có gọi `Next` hay không. Đó là điểm khác với pipeline. `CouponRules` trả lỗi mà không gọi `Next`, nên
  các bước sau không chạy (`A_refusal_stops_the_chain_nothing_after_it_runs`).
- Handler **không biết nhau**. Thứ tự nằm ở `Standard`, một chỗ duy nhất, và comment của nó trỏ tới glossary.
- Một handler chỉ thuộc **một** chuỗi: `LinkTo` lần hai sẽ ném lỗi, tránh trường hợp hai chuỗi dùng chung một node rồi đè `_next` của
  nhau.
- Chuỗi được dựng **một lần** (static) và sau đó không đổi. `PricingService` vẫn không có field, nên convention test "domain service
  stateless" vẫn xanh.

`PricingService.Quote` giờ chỉ còn vài dòng: dựng `DiscountRequest`, gọi `DiscountChain.Standard.Handle(...)`, rồi tính phí ship
trên `Remaining`. Tham số `Coupon?` trở thành `IReadOnlyCollection<Coupon>?`.

### Bước 4: Hợp đồng API thay đổi kiểu **thêm vào** (Lab 19)

```csharp
public sealed record CheckoutRequest(string? CouponCode, string? Carrier = null, string? Zone = null,
    IReadOnlyList<string>? CouponCodes = null);   // thêm field optional → client cũ vẫn chạy, không cần /api/v2
```

`CheckoutCartCommand.AllCouponCodes()` gộp `couponCode` cũ với `couponCodes` mới, bỏ trùng không phân biệt hoa thường. Validator
giới hạn tối đa 5 mã. Việc "được chồng hay không" là **luật domain** (`CouponRules`), handler của Application chỉ tìm coupon.

### Bước 5: Một cột DB quá ngắn

Lý do giảm giá giờ liệt kê mọi dòng. Với hai mã coupon dài 30 ký tự, chuỗi dài khoảng 137 ký tự, trong khi cột `DiscountReason`
là `varchar(100)`. Test integration `A_fully_stacked_discount_reason_fits_in_its_column` bắt được lỗi
`22001: value too long for type character varying(100)`. Migration `WidenDiscountReason` nới cột lên 250.

```powershell
dotnet test   # solution: 456 xanh (32 test integration cần Docker)
```

> **Test cũ đổi kỳ vọng:** 5 test "giảm giá không cộng dồn" (từ Lab 10–23) giờ khẳng định điều ngược lại, ví dụ
> `Discounts_stack_each_percentage_on_what_is_left`: 145.000 chứ không phải 150.000. Đây là thay đổi luật nghiệp vụ, nên test
> phải đổi theo, và tên test nói rõ luật mới.

## ⚖️ So sánh phương án

Ba thiết kế nằm trong `tests/…/Discounts/DiscountModels.cs`. `DiscountContractTests` chạy **cùng bảng 10 dòng** (kể cả trần,
lỗi trùng loại, coupon hết hạn) cho cả ba, tổng cộng 30 case.

| | (1) `if/else` trong một hàm | (2) Chain of Responsibility ✅ | (3) Pipeline | (4) Rules engine tự viết |
|---|---|---|---|---|
| Thêm một loại giảm giá | Sửa hàm | 1 class + 1 dòng trong `Standard` | 1 step trong danh sách | 1 rule + chọn priority |
| Thứ tự nhìn thấy ở | Rải trong code | Danh sách `Of(...)` | Danh sách `Steps` | Các con số `Priority` (khai báo lộn xộn vẫn chạy) |
| Dừng giữa chừng | `return` | ✅ handler không gọi `Next` | Chỉ khi lỗi | Cờ `StopAfter` |
| Bẫy riêng | Hàm phình to | Quên gọi `Next` → âm thầm bỏ qua mọi bước sau | Không có cách "bỏ qua phần còn lại" có chủ đích | Gõ nhầm priority cũng dễ như đổi chỗ hai dòng; chaining khó debug |
| Luật từ DB / người không code sửa | ❌ | ❌ | ❌ | ✅ (nhưng xem cảnh báo của Fowler) |
| Test | Một khối | Từng handler + `Spy` + bảng | Từng step + bảng | Từng rule + bảng |

**Khi nào chọn cách nào:**
- **Pipeline** khi **mọi** bước luôn chạy theo thứ tự cố định. Đây là lựa chọn đơn giản nhất. Thật ra bài toán của lab gần với
  pipeline: chỉ `CouponRules` cần dừng, và dừng bằng lỗi.
- **Chain of Responsibility** khi một bước có thể **quyết định dừng** hoặc **tự xử lý trọn** (ví dụ coupon "độc quyền" không cho
  chồng gì thêm), hoặc khi chuỗi được ghép khác nhau theo ngữ cảnh (kênh B2B dùng chuỗi không có khuyến mãi). Lab chọn CoR vì
  Marketing đã báo trước sẽ có "flash coupon độc quyền". Ngày đó, handler chỉ cần không gọi `Next`.
- **Rules engine** khi số luật lớn và **dữ liệu hoá** được (bật/tắt theo chiến dịch, đọc từ DB). Fowler cảnh báo: dựng thì dễ,
  bảo trì thì khó, chaining khó lý giải, và lời hứa "business tự viết luật" hiếm khi thành sự thật. Nếu dùng, nên giữ engine hẹp,
  ít luật, và test bằng dữ liệu thật.
- **`if/else`** khi chỉ có 2–3 luật cố định. Đừng dựng chain cho có.

**CoR khác Decorator ở đâu (Lab 25)?** Cấu trúc giống nhau (object giữ tham chiếu tới object kế tiếp), nhưng handler CoR **được
phép dừng** chuỗi, còn decorator thì **luôn** gọi object nó bọc và chỉ thêm việc trước hoặc sau.

## 💥 Break & Fix

**Kịch bản 1: đổi thứ tự (đúng như SPEC).** Trong `DiscountChain.Standard`, đổi chỗ `PercentCouponDiscount` và
`AmountCouponDiscount` ("trừ tiền trước cho dễ hiểu"). Kết quả là 4 test đỏ:

```
DiscountContractTests(design: "chain", row: full stack in order)
  state.Discount should be 330,500 VND but was 320,500 VND
DiscountContractTests(design: "chain", row: cap at 50%)        ← lý do giảm in sai thứ tự
DiscountChainTests.The_standard_chain_runs_in_the_order_agreed_with_finance
CheckoutCartHandlerTests.A_percentage_and_an_amount_coupon_stack_old_and_new_field_together
```

Hai thiết kế còn lại vẫn xanh, vì cùng một bảng chỉ ra đúng thiết kế nào đã lệch. **Fix:** trả lại thứ tự. Nếu nghiệp vụ *thật sự*
muốn đổi, hãy sửa glossary (*Discount Order*) và các con số trong bảng **cùng** với code, sau khi anh Nam đồng ý.

**Kịch bản 2: cùng lỗi trong rules engine.** Trong `RulesEngineCalculator`, đổi priority của "amount coupon" từ 500 thành 350
(nhỏ hơn "percentage coupon" 400). Chỉ các dòng `design: "rules"` đỏ (full stack, cap). Bài học: dù thứ tự là con số hay là
dòng code thì cũng dễ sai như nhau. Thứ cứu ta là **bảng test**.

**Kịch bản 3: cột DB.** Trả `DiscountReason` về `HasMaxLength(100)` (bỏ migration `WidenDiscountReason`). Mọi test nhanh vẫn
xanh, chỉ test integration bắt được `Npgsql.PostgresException : 22001: value too long for type character varying(100)`. Ở
production, lỗi này sẽ là một khách không đặt được đơn dịp 12.12.

## 🔭 Quan sát

- `DiscountContractTests` gồm 10 dòng × 3 thiết kế. Mỗi con số được tính tay, ghi ngay trong comment của bảng.
- `DiscountChainTests.Each_handler_passes_on_by_itself`: `Spy` thấy state **sau** `MemberDiscount` (50.000).
- `The_cap_remembers_what_it_cut`: `Discount` = 500.000 nhưng `Applied` vẫn giữ dòng 700.000, để kế toán đối soát được.
- `DiscountReason` của một đơn bị chạm trần: `Platinum member 8% + Promotion WELCOME-VIP + Coupon BIG50 + Coupon GIAM100K, capped at 50%`.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ (bật Rancher Desktop cho test integration).
- [ ] Tự tính lại được dòng "full stack in order" (330.500) bằng tay.
- [ ] Giải thích được vì sao trần nằm **cuối** chuỗi còn `CouponRules` nằm **đầu**.
- [ ] Nói được khi nào chọn pipeline thay vì chain.

## 🎤 Góc phỏng vấn

<details><summary>1. Chain of Responsibility là gì? Cho ví dụ trong .NET.</summary>

Một chuỗi handler cùng interface, mỗi handler xử lý phần của mình rồi **tự quyết** chuyển tiếp hay dừng. Người gửi không biết ai xử
lý. Ví dụ: middleware ASP.NET Core (`next()`, short-circuit như static files), `DelegatingHandler` của `HttpClient`, chuỗi giảm giá
của lab.
</details>

<details><summary>2. CoR khác Pipeline và Decorator thế nào?</summary>

- **Pipeline**: một vòng lặp chạy mọi bước theo thứ tự, không bước nào quyết định thay vòng lặp.
- **CoR**: chính handler quyết định có gọi bước tiếp hay không.
- **Decorator**: cấu trúc giống CoR, nhưng luôn gọi object được bọc và chỉ thêm hành vi, không chặn luồng.
</details>

<details><summary>3. Làm sao đảm bảo thứ tự áp giảm giá không bị đổi nhầm?</summary>

- Đặt tên cho luật trong UL (*Discount Order*) và viết thứ tự ở một chỗ duy nhất.
- Có bảng contract test chốt **con số** (không chỉ "có giảm"), gồm các dòng nhạy với thứ tự.
- Có thêm một test khẳng định đúng danh sách handler.
- Mọi thay đổi phải có xác nhận của nghiệp vụ.
</details>

<details><summary>4. Khi nào nên dùng rules engine?</summary>

Khi luật nhiều, thay đổi thường xuyên theo dữ liệu, và có quy trình test bằng dữ liệu thật. Fowler cảnh báo: dễ dựng nhưng khó bảo
trì, chaining khó debug, và business hiếm khi tự viết luật được. Nên bắt đầu bằng code (chain hoặc pipeline). Khi thật cần, dùng một
engine hẹp, dành riêng cho domain.
</details>

<details><summary>5. Trần giảm giá 50% đặt ở đâu? Hoá đơn ghi thế nào?</summary>

Đặt ở **cuối** chuỗi, vì nó phải thấy mọi khoản giảm. State giữ `CappedFrom` và các dòng `Applied` gốc, nên hoá đơn ghi đủ từng dòng
kèm "capped at 50%". Không âm thầm sửa từng dòng.
</details>

**Mẫu STAR:**
> **S:** 12.12 cho cộng dồn hạng + khuyến mãi + coupon, kế toán đòi thứ tự cố định và trần 50%. Hàm "lấy mức tốt nhất" cũ không mở
> rộng được. **T:** Thứ tự là luật có tên, test chốt từng con số. **A:** Mỗi loại giảm giá là một handler của Chain of
> Responsibility. `CouponRules` có thể dừng chuỗi, `DiscountCap` đứng cuối, state bất biến. Bảng contract 10 dòng chạy cho chain,
> pipeline và rules engine. Field `couponCodes` được thêm vào API mà không phá v1. **R:** Đổi thứ tự thì test đỏ với đúng con số
> lệch (330.500 → 320.500). Phát hiện cột `DiscountReason` quá ngắn trước khi lên production.

## 📚 Đọc thêm

- ⭐ [Chain of Responsibility — Refactoring.Guru](https://refactoring.guru/design-patterns/chain-of-responsibility) —
  Handler / Base Handler / Concrete Handlers / Client; handler được dừng chuỗi; so sánh với Decorator.
- ⭐ [ASP.NET Core Middleware — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/middleware/) — một
  chain thật trong .NET: `next`, short-circuit, terminal middleware, vì sao thứ tự quan trọng.
- [Rules Engine — Martin Fowler (bliki)](https://martinfowler.com/bliki/RulesEngine.html) — production rule system, chaining
  và lý do nên dè dặt.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Một loại giảm giá "không bao giờ chạy" | Handler trước nó quên `return Next(...)` | Test bằng `Spy` sau handler; review: mọi nhánh thành công đều gọi `Next` |
| Tổng tiền lệch vài chục nghìn so với hoá đơn | Đổi thứ tự, hoặc tính % trên giá gốc thay vì phần còn lại | Thứ tự theo *Discount Order*; `state.Remaining` |
| `InvalidOperationException: … is already linked` | Dùng lại một handler ở hai chuỗi | Mỗi chuỗi tạo handler mới |
| `22001: value too long for type character varying(100)` | Lý do giảm giá dài hơn cột | Migration nới cột; test integration với dữ liệu "dài nhất" |
| Giảm giá âm / tổng âm | Coupon trừ tiền lớn hơn phần còn lại | `DiscountState.Add` chỉ cấp tối đa `Remaining` |
| Client cũ hỏng khi thêm nhiều coupon | Đổi `couponCode` thành `couponCodes` | **Thêm** field optional, gộp cả hai (Lab 19) |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu, đạt **≥ 25/30**.
