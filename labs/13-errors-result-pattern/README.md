# Lab 13 — Errors & Result pattern: "API trả 500 cho lỗi nghiệp vụ"

> Module 1 · ~3 giờ · Yêu cầu: Lab 12 · Jira: `TECH-189`

## 🎫 Ticket

> **SF-1109** · Người báo: **Team Mobile** + **SRE** · Ưu tiên: **High**
>
> "App mobile không phân biệt được 'đơn đã thanh toán rồi', 'sản phẩm ngừng bán' hay 'coupon hết hạn' — API trả về mỗi một câu
> tiếng Anh trong `error`, có chỗ còn ra **500**. Mình phải `if (message.Contains("expired"))` để dịch sang tiếng Việt. SRE thì
> than: mỗi ngày log có hàng nghìn `DomainException` vì sản phẩm ngừng bán còn nằm trong giỏ — alert lỗi thật bị chìm."

**Nhiệm vụ:** lỗi nghiệp vụ **dự kiến** trả về `Result` với `Error` có **mã ổn định** (`order.not_awaiting_payment`…); API
chuyển `Error` thành 400/404/409; exception chỉ dành cho điều **không mong đợi**. 36 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Ba loại lỗi — ba cách xử lý

| Loại | Ví dụ ShopFlow | Cách xử lý |
|---|---|---|
| **Lỗi nghiệp vụ dự kiến** — khách làm được, xảy ra hằng ngày | Trả tiền lần 2, coupon hết hạn, sản phẩm ngừng bán, quá 3 đơn chưa trả | `Result` + `Error` (code) → 400/404/409 |
| **Input sai định dạng** — client lẽ ra không được gửi | Số lượng 0, SKU có ký tự lạ | VO throw `DomainException` khi tạo; Lab 15 validate trước khi vào domain → 400 |
| **Lỗi không mong đợi** — bug, hạ tầng | Database sập, `NullReferenceException`, đọc `Value` của Result lỗi | Exception, **không bắt**; handler cấp cao nhất log + 500 |

Từ Lab 06 đến 12, ShopFlow dùng `DomainException` cho **cả ba** — đó là nguồn gốc của ticket:

- **Ẩn trong chữ ký:** `void Ship()` không cho biết nó có thể từ chối. Caller quên `try/catch` → 500.
- **Không có mã:** client chỉ có `ex.Message` (tiếng Anh, có thể đổi chữ bất cứ lúc nào).
- **Exception như `goto`:** luồng nhảy ra khỏi nhiều tầng; đọc code không thấy đường đi của lỗi.
- **Ồn & tốn:** exception cho việc xảy ra hằng ngày làm log/APM nhiễu, che lỗi thật.

### Result pattern

```csharp
public sealed record Error(string Code, string Message, ErrorType Type = ErrorType.Conflict);   // Validation | NotFound | Conflict

public Result Ship()
{
    if (Status != OrderStatus.Paid) return OrderErrors.NotPaid;   // implicit Error → Result.Failure
    Status = OrderStatus.Shipped;
    Raise(new OrderShipped(Id, CustomerId));
    return Result.Success();
}
```

- Lỗi **là một phần chữ ký** → caller buộc phải nhìn thấy (`if (result.IsFailure) return result.Error;`).
- `OrderErrors` là **danh mục** — mã lỗi là hợp đồng với client (đổi mã = breaking change).
- Hai `Error` **bằng nhau khi cùng code** — message có thể chứa chi tiết (số tiền, SKU).
- Đọc `Value` của một Result lỗi → `InvalidOperationException`: đó là **bug** của caller, nên là exception.

### Khi nào vẫn throw?

| Throw | Return `Result` |
|---|---|
| Invariant bị vi phạm do **bug** (Entity với id rỗng) | Khách yêu cầu điều nghiệp vụ không cho phép **lúc này** |
| VO nhận input sai định dạng (Lab 15 chặn trước) | Lỗi mà UI cần hiển thị theo mã |
| Hạ tầng hỏng (DB, mạng) | Lỗi xảy ra thường xuyên trong luồng bình thường |

### `ErrorType` → HTTP: một chỗ duy nhất

```csharp
public static int StatusCodeOf(Error error) => error.Type switch
{
    ErrorType.Validation => 400, ErrorType.NotFound => 404, ErrorType.Conflict => 409, _ => 500,
};
```

Domain nói **cái gì** sai (code + loại); API quyết định web diễn đạt thế nào. Lab 19 đổi body thành RFC 9457 ProblemDetails.

## 🛠️ Giải quyết

```powershell
cd labs/13-errors-result-pattern/start
dotnet test   # 36 đỏ — `Result`, `Error`, `OrderErrors`, `CartErrors` đã có; method vẫn throw (TODO Lab 13)
```

### Bước 1 — Đọc `Common/Error.cs`, `Common/Result.cs`, `Ordering/OrderErrors.cs`

Hiểu implicit conversion: `return OrderErrors.NotPaid;` trong method trả `Result`, và `return order;` trong method trả
`Result<Order>`.

### Bước 2 — Domain: đổi `throw` thành `return`

Theo từng `// TODO Lab 13` trong `Order`, `Cart`, `PriceList`, `PricingService`, `UnpaidOrdersPolicy`:

```csharp
// trước
if (Status != OrderStatus.Paid) throw new DomainException(OrderErrors.NotPaid.Message);
// sau
if (Status != OrderStatus.Paid) return OrderErrors.NotPaid;
```

Khi một method gọi method khác trả Result, **lan truyền** lỗi:

```csharp
var price = prices.PriceOf(item.Sku);
if (price.IsFailure) return price.Error;
```

### Bước 3 — Application: handler trả `Result<Guid>` / `Result`

Không thấy khách → `CustomerErrors.NotFound`; coupon không có → `OrderErrors.CouponUnknown(code)`. Lỗi đầu tiên → dừng,
**không lưu, không phát event** (test `A_refused_command_is_neither_saved_nor_announced`).

### Bước 4 — Api: `ErrorHttpMapping.StatusCodeOf`

Điền `switch` ở trên. `catch (DomainException)` chỉ còn cho input sai định dạng từ VO.

```powershell
dotnet test   # solution: 186 test xanh
dotnet run --project src/ShopFlow.Api   # chạy ShopFlow.Api.http: trả tiền 2 lần → 409 order.not_awaiting_payment
```

## 💥 Break & Fix

1. "Sản phẩm ngừng bán thì cứ throw cho nhanh", trong `PriceList.PriceOf`:
   ```csharp
   _prices.TryGetValue(sku, out var price) ? price : throw new DomainException($"{sku} is no longer sold.");
   ```
2. Vẫn **compile** (throw expression hợp kiểu với `Result<Money>`) — trình biên dịch không cứu được bạn.
3. `dotnet test` → **2 test đỏ**: `A_product_that_is_no_longer_sold_stops_the_checkout` và
   `A_discontinued_product_stops_the_checkout`. `CheckoutCartHandler` không `try/catch` → trong API đó là **500**, và mỗi giỏ
   có sản phẩm ngừng bán là một exception trong log (đúng nỗi đau của SRE).
4. **Fix:** `return OrderErrors.ProductNotSold(sku);` — lỗi đi theo chữ ký `Result<Money>`, `Cart.Checkout` lan truyền,
   handler trả `product.not_sold` → API 400.

## 🔭 Quan sát

- Test `Commands_that_can_be_refused_return_a_result_instead_of_throwing`: không method command nào của `Order`/`Cart` trả
  `void` — chữ ký nói rõ "có thể bị từ chối".
- `Every_error_code_is_unique` và `Every_error_code_looks_like_context_dot_snake_case`: danh mục lỗi được test như một hợp
  đồng.
- `OrderBuilder` (Lab 11) giờ **throw** khi domain từ chối một bước: trong test setup, bị từ chối là bug của test.
- Chạy `.http`: `customer.not_found` → 404, `coupon.expired` → 400, trả tiền lần hai → 409.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Phân loại được một lỗi bất kỳ vào 3 nhóm và nói cách xử lý.
- [ ] Giải thích vì sao Error so sánh theo code, và vì sao mã lỗi là hợp đồng.
- [ ] Biết khi nào **vẫn** nên throw.

## 🎤 Góc phỏng vấn

<details><summary>1. Exception hay Result cho lỗi nghiệp vụ?</summary>

Lỗi **dự kiến** (khách có thể gây ra, xảy ra thường xuyên, UI cần xử lý) → Result: hiện rõ trong chữ ký, không nhảy luồng, có
mã cho client. Lỗi **không mong đợi** (bug, hạ tầng) → exception, không bắt nếu không biết xử lý; handler cấp cao nhất log và
trả 500.
</details>

<details><summary>2. Nhược điểm của Result pattern?</summary>

Code dài hơn (`if (r.IsFailure) return r.Error;` khắp nơi), dễ "nuốt" lỗi nếu bỏ qua giá trị trả về, C# không có cú pháp hỗ trợ
sẵn như Rust `?`. Có thể giảm bằng extension `Bind/Map` hoặc thư viện (CSharpFunctionalExtensions, ErrorOr) — đổi lại thêm khái
niệm cho team.
</details>

<details><summary>3. Mã lỗi để làm gì khi đã có message?</summary>

Message cho người đọc, có thể đổi chữ/dịch. Code là hợp đồng máy đọc: client dịch theo code, dashboard đếm theo code, test so
theo code. Đổi code là breaking change.
</details>

<details><summary>4. Invariant bị vi phạm thì throw hay Result?</summary>

Nếu đó là input từ người dùng mà domain có thể từ chối → Result (hoặc validate ở biên). Nếu nó chỉ xảy ra do bug (code gọi
sai) → exception: đó là "không thể xảy ra" và cần fail nhanh.
</details>

<details><summary>5. Ánh xạ lỗi domain sang HTTP ở đâu?</summary>

Ở một chỗ duy nhất trong layer API (ở đây `ErrorHttpMapping`). Domain chỉ phân loại (Validation / NotFound / Conflict), không
biết HTTP.
</details>

**Mẫu STAR:**
> **S:** API dùng exception cho mọi lỗi nghiệp vụ; client mobile phải so chuỗi message, có chỗ ra 500, log nhiễu. **T:** Lỗi
> nghiệp vụ có mã ổn định và status code đúng, exception chỉ cho lỗi thật. **A:** `Result`/`Error` với danh mục `OrderErrors`,
> handler lan truyền lỗi, một chỗ ánh xạ `ErrorType` → 400/404/409, test convention cho mã lỗi. **R:** Mobile dịch theo code,
> hết 500 do nghiệp vụ, log exception chỉ còn lỗi thật.

## 📚 Đọc thêm

- ⭐ [Error handling: Exception or Result? — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/error-handling-exception-or-result/) — ranh giới lỗi dự kiến / không mong đợi.
- ⭐ [Always-Valid Domain Model — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/always-valid-domain-model/) — invariant vs validation đầu vào.
- [Validation and DDD — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/validation-and-ddd/) — IsValid, TryExecute, Execute/CanExecute.
- [Best practices for exceptions — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/standard/design-guidelines/exceptions) — quy ước exception trong .NET.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Bỏ qua giá trị trả về của `order.Ship()` | Thói quen gọi method `void` | Luôn kiểm `IsFailure`; test convention chặn method `void` |
| Dùng `Result` cho cả lỗi DB | "Result thay hết exception" | Lỗi hạ tầng vẫn là exception |
| `try/catch (Exception)` rồi trả 400 | Bắt lỗi không biết xử lý | Chỉ bắt cái mình hiểu; còn lại để handler cấp cao → 500 |
| So `Error.Message` trong client/test | Không có mã | So `Error.Code` |
| Domain trả `404` / `IActionResult` | Domain biết HTTP | Domain trả `ErrorType`; API ánh xạ |
| Đổi tên code lỗi khi refactor | Không coi code là hợp đồng | Thêm code mới, giữ code cũ / version |
| Đọc `result.Value` không kiểm | Giả định thành công | `IsSuccess` trước, hoặc test helper `ShouldSucceed()` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
