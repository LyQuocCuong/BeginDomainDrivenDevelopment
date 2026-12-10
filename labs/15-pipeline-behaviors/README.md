# Lab 15 — Pipeline behaviors: "Validation copy khắp nơi, quên log, quên transaction"

> Module 2 · ~3 giờ · Yêu cầu: Lab 14 · Jira: `TECH-191`

## 🎫 Ticket

> **SF-1202** · Người báo: **SRE** + **Team Mobile** · Ưu tiên: **High**
>
> "Gửi `quantity: 0` thì API trả 500 (exception từ `Quantity`), gửi 3 lỗi thì chỉ báo lỗi đầu tiên. Mỗi handler tự log theo
> kiểu riêng, có handler không log gì — sự cố hôm qua không biết use case nào chậm. Cần làm **một lần**, áp cho **mọi** use case."

**Nhiệm vụ:** chèn **pipeline** quanh mọi handler trong `Dispatcher`: `LoggingBehavior` (log một dòng: tên use case, kết quả,
thời gian) và `ValidationBehavior` (FluentValidation, trả **mọi** lỗi đầu vào cùng lúc thành `validation.failed` → 400).
8 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Cross-cutting concern → Decorator

Log, validation, transaction, retry, đo thời gian… cần ở **mọi** use case nhưng không thuộc nghiệp vụ của use case nào.
Viết trong từng handler → copy, quên, lệch nhau. **Decorator** (còn gọi Wrapper): bọc handler bằng object cùng "hình dạng",
làm việc trước/sau rồi gọi tiếp vào trong.

```
Logging( Validation( PlaceOrderHandler ) )
  │         │            └─ chỉ còn nghiệp vụ: load → domain → save → events
  │         └─ request sai định dạng → trả validation.failed, KHÔNG gọi handler
  └─ đo thời gian, ghi một dòng cho cả request (kể cả request bị từ chối)
```

```csharp
public interface IPipelineBehavior<in TRequest, TResult>
{
    Task<TResult> HandleAsync(TRequest request, Func<Task<TResult>> next, CancellationToken ct = default);
}
```

**Thứ tự quan trọng:** behavior đăng ký trước nằm **ngoài**. Logging ngoài Validation → request sai cũng được log. Đảo ngược thì
request sai biến mất khỏi log.

### Validation đầu vào ≠ invariant domain

| | Input validation (Lab 15) | Invariant / luật domain (Lab 08–13) |
|---|---|---|
| Hỏi | Request có **đúng hình dạng**? (bắt buộc, format, khoảng) | Có **được phép** làm điều này **bây giờ**? |
| Cần state? | Không | Có (đơn đã thanh toán, 3 đơn chưa trả…) |
| Ở đâu | `AbstractValidator<TCommand>` + `ValidationBehavior` | Aggregate, domain service |
| Lỗi | Tất cả lỗi field cùng lúc, `validation.failed` + `Details` | Lỗi đầu tiên, mã riêng (`order.not_paid`) |

Không copy luật format: validator gọi **chính** `Sku.IsValid`, `Quantity.IsValid`, `Email.IsValid` của value object. Constructor
VO vẫn throw — **lớp phòng thủ cuối**, nếu có code nào bỏ qua pipeline.

### Fail fast và kiểu trả về

Request sai không load aggregate, không chạm DB. Behavior generic theo `TResult`; nếu `TResult` là `Result`/`Result<T>` thì trả
failure (`FailureFactory`), còn query trả DTO không có cách nói "không hợp lệ" → `ValidationException`.

## 🛠️ Giải quyết

```powershell
cd labs/15-pipeline-behaviors/start
dotnet test   # 8 đỏ — TODO ở Abstractions/Dispatcher.cs, Behaviors/*.cs, Ordering/PlaceOrder.cs
```

### Bước 1 — `Pipeline.Run` trong `Dispatcher`

```csharp
var next = handler;
foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResult>>().Reverse())
{
    var inner = next;
    next = () => behavior.HandleAsync(request, inner, ct);
}
return next();
```

`Reverse()` vì ta bọc từ trong ra ngoài: behavior cuối bọc handler trước, behavior đầu tiên bọc ngoài cùng. Test
`Behaviors_run_in_registration_order_outermost_first` kiểm tra đúng thứ tự.

### Bước 2 — `ValidationBehavior`

Chạy mọi `IValidator<TRequest>`, gom **mọi** lỗi; không lỗi → `await next()`; có lỗi → `Error.Validation("validation.failed", …)`
với `Details` nhóm theo `PropertyName` (`"Lines[0].Quantity"`).

### Bước 3 — `PlaceOrderCommandValidator`

```csharp
RuleFor(c => c.CustomerId).NotEmpty();
RuleFor(c => c.Lines).NotEmpty();
RuleForEach(c => c.Lines).ChildRules(line =>
{
    line.RuleFor(l => l.Sku).Must(Sku.IsValid);
    line.RuleFor(l => l.Quantity).Must(Quantity.IsValid);
    line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0m);
});
```

Các command khác đã có validator; test `Every_command_has_an_input_validator` bắt command mới quên validator.

### Bước 4 — `LoggingBehavior`

Một dòng mỗi request: thành công → Information; `Result` thất bại → Information kèm mã lỗi (lỗi dự kiến không phải sự cố —
Lab 13); exception → Error rồi **throw lại**.

### Bước 5 — Đọc đăng ký trong `DependencyInjection.cs` và `Program.cs`

Open generic: `services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>))`. Validator đăng ký bằng
`AddValidatorsFromAssembly` (mặc định Scoped — tài liệu FluentValidation khuyên không dùng Singleton nếu chưa chắc). Endpoint
`POST /orders` **bỏ** `try/catch (DomainException)`.

```powershell
dotnet test   # solution: 223 test xanh
```

## 💥 Break & Fix

1. "Validation chậm quá", ai đó xoá dòng `services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));`.
2. `dotnet test` → **5 test đỏ**, ví dụ `Malformed_input_is_refused_before_the_domain_with_validation_failed`: thay vì
   `Result` thất bại, `Quantity` ném `DomainException`.
3. Trong API (đã bỏ `try/catch` ở Lab 15): `quantity: 0` → **500**. Đúng bug của ticket: input rác lọt vào domain.
4. **Fix:** đăng ký lại behavior. Ghi nhớ: VO throw là **lưới an toàn cuối**, không phải cơ chế báo lỗi cho người dùng.

## 🔭 Quan sát

- Chạy request cuối trong `ShopFlow.Api.http`: một response 400 với **4** lỗi trong `details`.
- Log console: `PlaceOrderCommand refused with validation.failed in 0 ms` — request sai vẫn có dấu vết.
- Thêm behavior mới (ví dụ đo SLA) = một class + một dòng đăng ký; không handler nào phải sửa.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Giải thích thứ tự behavior và vì sao `Reverse()`.
- [ ] Phân biệt input validation với invariant, cho ví dụ ShopFlow mỗi loại.
- [ ] Biết vì sao không dùng auto-validation của ASP.NET cho Minimal API.

## 🎤 Góc phỏng vấn

<details><summary>1. Pipeline behavior là gì? Liên quan pattern nào?</summary>

Decorator quanh handler: mỗi behavior làm việc trước/sau rồi gọi `next`. Dùng cho cross-cutting concern (log, validation,
transaction, retry, cache) để handler chỉ còn nghiệp vụ. MediatR gọi là `IPipelineBehavior`.
</details>

<details><summary>2. Validation đặt ở đâu trong Clean Architecture + DDD?</summary>

Hai nơi, hai mục đích: input validation ở Application (hình dạng request, không cần state, trả mọi lỗi); invariant ở Domain (luật
nghiệp vụ, cần state). VO vẫn tự validate làm lớp phòng thủ cuối.
</details>

<details><summary>3. Thứ tự behavior có quan trọng không?</summary>

Có. Ví dụ Logging phải ngoài Validation để request sai cũng được log; Transaction nên trong Validation để request sai không mở
transaction.
</details>

<details><summary>4. Làm sao tránh viết luật format hai lần (validator và VO)?</summary>

Đưa luật vào VO dưới dạng hàm tĩnh (`Sku.IsValid`) và để cả constructor lẫn validator gọi nó.
</details>

<details><summary>5. Lỗi validation trả về như thế nào?</summary>

400 với mã chung (`validation.failed`) và chi tiết theo field để client hiển thị cạnh từng ô nhập; Lab 19 chuẩn hoá thành
ProblemDetails `errors`.
</details>

**Mẫu STAR:**
> **S:** Input sai gây 500, mỗi handler log/validate một kiểu. **T:** Xử lý cross-cutting một lần cho mọi use case. **A:** Pipeline
> decorator trong dispatcher; ValidationBehavior với FluentValidation dùng lại luật của VO; LoggingBehavior một dòng mỗi request;
> test convention "mỗi command có validator". **R:** Input sai → 400 với mọi lỗi field; log đồng nhất; handler ngắn hơn.

## 📚 Đọc thêm

- ⭐ [FluentValidation docs](https://docs.fluentvalidation.net/en/latest/) — đặc biệt các trang *Collections*, *ASP.NET Core*, *Dependency Injection*.
- [Decorator pattern — Refactoring.Guru](https://refactoring.guru/design-patterns/decorator) — nền tảng của pipeline.
- [Implement the application layer using the Web API — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — mục mediator & pipeline (LogBehavior, ValidatorBehavior).
- [Validation and DDD — Vladimir Khorikov](https://enterprisecraftsmanship.com/posts/validation-and-ddd/) — đặt validation ở đâu.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Validator kiểm "khách có 3 đơn chưa trả" | Trộn luật domain vào input validation | Luật cần state ở domain/handler |
| Copy regex SKU vào validator | Không tái sử dụng VO | `Sku.IsValid` |
| Quên `Reverse()` | Bọc sai thứ tự | Behavior đầu tiên phải ngoài cùng |
| Behavior nuốt exception | `catch` rồi trả mặc định | Log rồi `throw;` |
| Validator đăng ký Singleton phụ thuộc service Scoped | Lifetime sai | Mặc định Scoped/Transient |
| Dùng `FluentValidation.AspNetCore` auto-validation | Hướng dẫn cũ | Validate trong pipeline của application |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
