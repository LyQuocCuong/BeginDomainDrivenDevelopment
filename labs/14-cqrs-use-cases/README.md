# Lab 14 — CQRS & Use Cases: "Controller 400 dòng, không biết use case nào ở đâu"

> Module 2 · ~3 giờ · Yêu cầu: Lab 13 · Jira: `TECH-190`

## 🎫 Ticket

> **SF-1201** · Người báo: **Minh (Tech Lead)** · Ưu tiên: **Medium**
>
> "Sắp thêm hủy đơn, giao hàng, hoàn tiền, admin… Mỗi endpoint lại inject 1 handler cụ thể, `AddApplication()` mỗi use case
> một dòng, quên đăng ký là chạy mới biết. Có bạn còn muốn trả nguyên `Order` cho màn admin 'cho nhanh'. Cần một cách tổ chức
> use case thống nhất: biết ngay đâu là ghi, đâu là đọc, và API không cần biết class nào xử lý."

**Nhiệm vụ:** mỗi use case là một **Command** hoặc **Query** + đúng **một Handler**; một `IDispatcher` nhỏ tự viết (không
MediatR); handler tự đăng ký bằng scan assembly; thêm `CancelOrderCommand`, `GetOrderByIdQuery`. 14 test đỏ phải xanh.

## 🔍 Vì sao vấn đề này xảy ra

### Command vs Query — CQS lên tầng use case

| | Command | Query |
|---|---|---|
| Ý nghĩa | Yêu cầu **thay đổi** (có thể bị từ chối) | Hỏi **dữ liệu** |
| Tên | Động từ mệnh lệnh: `PlaceOrder`, `CancelOrder` | `GetOrderById` |
| Trả về | Càng ít càng tốt: `Result`, id | DTO |
| Đụng domain | Load aggregate → gọi method → lưu → phát event | Đọc + map, **không** đổi state, **không** phát event |

Bertrand Meyer gọi ở mức method là **CQS** (một method hoặc trả state hoặc đổi state). **CQRS** (Greg Young) đẩy ý đó lên mức
**model**: model để ghi (aggregate, invariant) khác model để đọc (DTO, projection). Lab 14 làm bản **đơn giản**: cùng một
database, tách code đọc/ghi. Lab 17 tách read side thật (projection không qua aggregate).

### Vì sao không trả entity

Nếu `GetOrderForAdminQuery` trả `Order`:
- API serialize cả `DomainEvents`, `Price`… — hợp đồng API **dính chặt** vào domain model; đổi tên field trong domain = breaking
  change cho client.
- Presentation có thể gọi `order.Cancel()` mà không lưu, không phát event — vượt qua use case.
- Use case trả **id hoặc DTO**; DTO là hợp đồng riêng của application.

### Dispatcher: vì sao tự viết?

MediatR từ **v13 (07/2025)** chuyển sang license kép (RPL 1.5 + thương mại, cần license key; bản Community miễn phí cho công
ty doanh thu < 5 triệu USD). Dự án cũ vẫn dùng MediatR ≤ 12 — cần đọc hiểu được. Lab này viết ~40 dòng làm đúng việc
`Send`: tìm handler trong DI theo kiểu runtime của request.

```csharp
public interface ICommand<TResult>;
public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct = default);
}

var placed = await dispatcher.SendAsync(new PlaceOrderCommand(...));   // TResult = Result<Guid>, suy ra từ ICommand<>
```

Kỹ thuật: reflection **một lần cho mỗi loại request** để dựng `CommandInvoker<TCommand, TResult>` (generic, biết kiểu cụ
thể), cache trong `ConcurrentDictionary`; các lần sau là gọi method có kiểu bình thường. `DomainEventDispatcher` (Lab 12) được
viết lại cùng cách — không còn `MethodInfo.Invoke` mỗi lần.

## 🛠️ Giải quyết

```powershell
cd labs/14-cqrs-use-cases/start
dotnet test   # 14 đỏ — TODO ở Abstractions/Dispatcher.cs, DependencyInjection.cs, Ordering/CancelOrder.cs
```

### Bước 1 — Đọc `Abstractions/Messaging.cs`

`ICommand<TResult>`, `IQuery<TResult>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `IDispatcher`. Các command hiện có
(`PlaceOrderCommand`, `CheckoutCartCommand`, `ConfirmPaymentCommand`) đã khai báo `: ICommand<Result<Guid>>` / `ICommand<Result>`.

### Bước 2 — `Dispatcher.SendAsync` / `QueryAsync`

```csharp
var invoker = (Invoker<TResult>)Invokers.GetOrAdd(command.GetType(),
    type => Activator.CreateInstance(typeof(CommandInvoker<,>).MakeGenericType(type, typeof(TResult)))!);
return invoker.InvokeAsync(command, services, ct);
```

`CommandInvoker<TCommand,TResult>` đã có sẵn: `services.GetRequiredService<ICommandHandler<TCommand,TResult>>()`.
Không có handler → `InvalidOperationException` — đó là **lỗi wiring**, không phải lỗi nghiệp vụ.

### Bước 3 — `AddHandlersFrom(assembly)`

Duyệt mọi class cụ thể, mọi interface generic có definition thuộc `ICommandHandler<,>`, `IQueryHandler<,>`,
`IDomainEventHandler<>` → `services.AddScoped(interface, class)`. Từ nay thêm use case **không** phải sửa
`DependencyInjection.cs`.

### Bước 4 — `CancelOrderHandler`

Khuôn chung của mọi command handler: load → `order.Cancel()` → save → dispatch event; không thấy đơn → `OrderErrors.NotFound`.

### Bước 5 — Đọc `Program.cs`

Mọi endpoint chỉ còn "HTTP → command/query → `IDispatcher` → HTTP". Endpoint mới: `POST /orders/{id}/cancel`,
`POST /customers/{id}/checkout`.

```powershell
dotnet test   # solution: 209 test xanh
```

## 💥 Break & Fix

1. Màn admin "cần hết", dev thêm:
   ```csharp
   public sealed record GetOrderForAdminQuery(Guid OrderId) : IQuery<Order?>;
   public sealed class GetOrderForAdminHandler(IOrderRepository orders) : IQueryHandler<GetOrderForAdminQuery, Order?> { ... }
   ```
2. Build xanh, scan tự đăng ký handler — **nhưng** `Use_cases_never_return_domain_objects` **đỏ**:
   `GetOrderForAdminQuery returns domain types Order — return an id or a DTO`.
3. Nếu lọt lên production: JSON chứa `domainEvents`, `price`… client bắt đầu phụ thuộc vào chúng; lần refactor domain tiếp theo
   làm vỡ app admin.
4. **Fix:** trả `OrderDto` (hoặc `AdminOrderDto` riêng với các field admin cần), map trong handler.

## 🔭 Quan sát

- `UseCaseConventionTests` chạy cho **mọi** command/query hiện có và sau này: đúng một handler, đăng ký được trong DI, là
  `sealed record`, không trả domain object.
- `A_command_without_a_handler_is_a_wiring_bug_not_a_business_error`: thiếu handler là exception, không phải `Result`
  (nhớ Lab 13).
- Đặt breakpoint ở `Invokers.GetOrAdd`: lambda chỉ chạy **lần đầu** cho mỗi loại command.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Phân biệt CQS, CQRS đơn giản (cùng DB), CQRS đầy đủ (read store riêng).
- [ ] Giải thích dispatcher tìm handler thế nào và vì sao chỉ reflection một lần.
- [ ] Biết tình trạng license MediatR và vì sao ShopFlow tự viết.

## 🎤 Góc phỏng vấn

<details><summary>1. CQRS là gì? Khác CQS thế nào?</summary>

CQS (Meyer): mỗi method hoặc trả dữ liệu hoặc thay đổi state. CQRS: dùng model khác nhau cho ghi và đọc. Bản đơn giản chỉ tách
code (cùng DB); bản đầy đủ có read store riêng, đồng bộ bất đồng bộ.
</details>

<details><summary>2. Khi nào KHÔNG nên dùng CQRS?</summary>

Domain/nghiệp vụ đơn giản, CRUD là đủ. Fowler cảnh báo CQRS thêm độ phức tạp rủi ro với đa số hệ thống và chỉ nên áp dụng cho
một phần (một bounded context), không phải toàn hệ thống.
</details>

<details><summary>3. Mediator/dispatcher mang lại gì? Nhược điểm?</summary>

Giảm coupling giữa API và handler, một chỗ để gắn pipeline (validation, logging, transaction — Lab 15). Nhược: thêm một lớp
gián tiếp, "go to definition" không đi thẳng tới handler, dễ lạm dụng để gọi handler lồng nhau.
</details>

<details><summary>4. Command nên trả về gì?</summary>

Càng ít càng tốt: kết quả thành công/thất bại và id của thứ vừa tạo. Không trả entity domain; client cần dữ liệu thì gọi query.
</details>

<details><summary>5. Bạn còn dùng MediatR không?</summary>

Từ v13 MediatR có license thương mại (miễn phí cho doanh nghiệp < 5 triệu USD doanh thu, giáo dục, môi trường non-production).
Chọn: trả license, giữ ≤ 12, dùng thư viện khác, hoặc tự viết dispatcher nhỏ như ShopFlow.
</details>

**Mẫu STAR:**
> **S:** Endpoint inject handler cụ thể, đăng ký DI thủ công, có ý định trả entity cho admin. **T:** Tổ chức use case thống
> nhất, tách đọc/ghi, API không biết handler. **A:** Command/Query + handler, dispatcher tự viết (reflection một lần + cache),
> scan assembly, test convention cho mọi use case. **R:** Thêm use case chỉ cần 2 class; quên handler hay trả entity đều bị test
> bắt trước khi merge.

## 📚 Đọc thêm

- ⭐ [CQRS — Martin Fowler](https://martinfowler.com/bliki/CQRS.html) — định nghĩa và **cảnh báo** khi nào không dùng.
- ⭐ [CQRS pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/cqrs) — vấn đề, lợi ích, rủi ro, khi nào dùng.
- [Apply simplified CQRS and DDD patterns — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/apply-simplified-microservice-cqrs-ddd-patterns) — CQRS đơn giản của eShop: một DB, hai model logic.
- ⭐ [Implement the application layer using the Web API — Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/microservice-application-layer-implementation-web-api) — command, command handler, mediator, DI.
- [AutoMapper and MediatR commercial editions launch today — Jimmy Bogard](https://www.jimmybogard.com/automapper-and-mediatr-commercial-editions-launch-today/) — điều kiện license MediatR v13.

## 🧯 Lỗi thường gặp

| Lỗi / hiểu lầm | Nguyên nhân | Cách sửa |
|---|---|---|
| Query gọi `SaveChangesAsync` / phát event | Nhầm đọc với ghi | Query chỉ đọc; cần đổi state → command |
| Command trả `Order` | "Cho tiện client" | Trả id/`Result`; client gọi query lấy DTO |
| Handler gọi handler khác qua dispatcher | Dùng dispatcher như service locator | Tách logic chung ra domain service / private method |
| Hai handler cho một command | Copy-paste | Test `Every_use_case_has_exactly_one_handler` |
| `MakeGenericType` mỗi request | Không cache | `ConcurrentDictionary` theo kiểu request |
| Tưởng CQRS bắt buộc hai database | Nhầm với CQRS đầy đủ | Bắt đầu bằng tách code, tách store khi thật sự cần |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
