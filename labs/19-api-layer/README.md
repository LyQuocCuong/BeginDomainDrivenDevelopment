# Lab 19 — API layer: "API trả về cả entity, lộ dữ liệu nội bộ"

> Module 2 · ~3 giờ · Yêu cầu: Lab 18 · Jira: `TECH-195`

## 🎫 Ticket

> **SF-1501** · Người báo: **Team Mobile** + **Security** · Ưu tiên: **High**
>
> "Mỗi endpoint trả lỗi một kiểu: lúc `{ code, error }`, lúc 404 rỗng, lúc 500 kèm **chuỗi kết nối DB** trong message. Có bạn
> định trả thẳng `Order` cho nhanh, JSON lòi ra `domainEvents`, `status: 1`, `{"value": "CASE-01"}`. Cần: **một** định dạng
> lỗi chuẩn, **không** lộ nội bộ, route có **version** để mobile bản cũ không vỡ."

**Nhiệm vụ:**
- `Program.cs` mỏng: endpoint tách nhóm trong `Endpoints/`, dưới `/api/v1`.
- Request contract riêng trong `Contracts/`.
- Mọi lỗi theo **RFC 9457 Problem Details**:
  - lỗi nghiệp vụ: `ToProblem()`;
  - exception: `IExceptionHandler`;
  - status trần (404 route lạ): `UseStatusCodePages`.

5 test đỏ trong project mới `ShopFlow.Api.Tests` (`WebApplicationFactory`).

## 🔍 Vì sao vấn đề này xảy ra

### Presentation layer: mỏng, và là ranh giới công khai

Trong Clean Architecture, API chỉ **dịch** HTTP ⇄ use case: đọc request → tạo command/query → dispatcher → dịch `Result` thành
HTTP. Không repository, không aggregate, không luật nghiệp vụ. Test `Endpoints_never_touch_aggregates_repositories_or_EF` giữ luật đó.

API còn là **hợp đồng công khai**: mobile bản cũ vẫn gọi nó nhiều tháng sau. Vì vậy:

| Thứ | Ở đâu | Vì sao tách |
|---|---|---|
| Request (`PlaceOrderRequest`…) | `Api/Contracts` | Đổi tên property của command không làm vỡ client; client không được set thứ server quyết định (sau này `customerId` lấy từ login) |
| Command/Query | Application | Hợp đồng **nội bộ** giữa API và use case |
| Response | DTO của Application (`OrderDto`…) | Dữ liệu phẳng, không hành vi. Khi API cần hình dạng riêng → thêm response contract ở `Api/Contracts` |
| Aggregate | **Không bao giờ** ra khỏi server | Lộ invariant nội bộ, event, VO wrapper; mọi refactor domain thành breaking change |

### Trả thẳng aggregate thì JSON trông thế nào (đo thật trong Break & Fix)

```json
{"customerId":{"value":"0193f0aa-…"},"customerEmail":{"value":"an@example.com"},
 "currency":{"code":"VND","decimalPlaces":0},"status":1,
 "lines":[{"sku":{"value":"CASE-01"},"quantity":{"value":2},"unitPrice":{"amount":150000,"currency":{…}},"lineTotal":{…}}],
 "refundableAmount":{…},"domainEvents":[],"id":{"value":"01a2660f-…"}}
```

Enum ra số, value object thành `{"value": …}`, thuộc tính tính toán và **event nội bộ** lộ ra. Đổi tên một property domain là app
mobile vỡ.

### Problem Details (RFC 9457) — một định dạng lỗi cho mọi lỗi

```json
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{ "type": "https://docs.shopflow.example/errors/validation.failed",
  "title": "The request is invalid.", "status": 400,
  "detail": "…", "code": "validation.failed", "traceId": "00-…",
  "errors": { "Lines[0].Sku": ["'bad sku' is not a valid SKU."], "Lines[0].Quantity": ["…"] } }
```

| Member | Ý nghĩa | ShopFlow |
|---|---|---|
| `type` | URI định danh **loại** lỗi | `TypeBase + error.Code` |
| `title` | Tóm tắt ngắn, **không đổi** giữa các lần | Theo `ErrorType` |
| `status` | Bản sao status HTTP | 400/404/409/500 |
| `detail` | Giải thích **lần này**, giúp client sửa, **không** phải thông tin debug | `error.Message` |
| `code` (extension) | Mã ổn định để client `switch` | `order.not_refundable`… |
| `errors` (extension) | Lỗi theo field | Từ `Error.Details` (Lab 15) |

### Ba nguồn lỗi, một đầu ra

| Nguồn | Ví dụ | Xử lý |
|---|---|---|
| Lỗi **dự kiến** (Result) | `customer.not_found`, `validation.failed` | `error.ToProblem()` trong endpoint |
| **Exception** | DB sập, bug | `UnexpectedExceptionHandler : IExceptionHandler` → 500 **không lộ gì**, chỉ `traceId`; log đầy đủ phía server |
| Status **trần** | 404 route không tồn tại | `UseStatusCodePages` + `AddProblemDetails` |

`UnexpectedExceptionHandler` cũng nhận diện exception "không phải lỗi server": `BadHttpRequestException` (JSON hỏng → 400),
`ConcurrencyConflictException` lọt ra từ một query (→ 409).

### Versioning cơ bản

`app.MapGroup("/api/v1")`. Thay đổi **breaking** (đổi tên field, đổi kiểu) → `/api/v2` chạy song song, v1 sống tới khi client
cuối cùng nâng cấp. Thêm field mới (không breaking) → vẫn v1. Dự án lớn hơn có thể dùng package `Asp.Versioning.Http` (header, query,
media type). Lab chỉ dùng URL segment cho đơn giản.

## 🛠️ Giải quyết

```powershell
cd labs/19-api-layer/start
dotnet test   # 5 đỏ — TODO ở src/ShopFlow.Api/Errors/ErrorHttpMapping.cs và UnexpectedExceptionHandler.cs
```

### Bước 1 — Đọc cấu trúc mới

```
ShopFlow.Api/
  Program.cs                  composition root + middleware + MapGroup("/api/v1")
  Contracts/OrderContracts.cs request/response công khai
  Endpoints/OrderEndpoints.cs MapOrderEndpoints(): handler là static method, mỗi cái 3–5 dòng
  Endpoints/CustomerEndpoints.cs
  Errors/ErrorHttpMapping.cs  Error → Problem Details
  Errors/UnexpectedExceptionHandler.cs
```

`Created` dùng `CreatedAtRoute(…, GetOrderRoute, new { id })`: URL `Location` sinh từ **tên** route, không viết tay.

### Bước 2 — `ErrorHttpMapping.ToProblem`

```csharp
var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
return error.Details is { } details
    ? TypedResults.ValidationProblem(details.ToDictionary(), error.Message, title: TitleOf(error),
        type: TypeBase + error.Code, extensions: extensions)
    : TypedResults.Problem(error.Message, statusCode: StatusCodeOf(error), title: TitleOf(error),
        type: TypeBase + error.Code, extensions: extensions);
```

### Bước 3 — `UnexpectedExceptionHandler.TryHandleAsync`

```csharp
var (status, title, code) = exception switch
{
    BadHttpRequestException bad => (bad.StatusCode, "The request could not be read.", "request.malformed"),
    ConcurrencyConflictException => (409, "The data was changed by someone else.", "concurrency.conflict"),
    _ => (500, "An unexpected error occurred.", "internal"),
};
if (status >= 500) logger.LogError(exception, "Unhandled exception for {Method} {Path}", http.Request.Method, http.Request.Path);
http.Response.StatusCode = status;
return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = new ProblemDetails
    { Status = status, Title = title, Type = ErrorHttpMapping.TypeBase + code, Extensions = { ["code"] = code } } });
```

`IProblemDetailsService` tự thêm `traceId`: khách hàng gửi mã này cho support, support tìm ra đúng dòng log.

### Bước 4 — Đọc `Program.cs` và test

- `AddProblemDetails()` + `AddExceptionHandler<UnexpectedExceptionHandler>()` + `UseExceptionHandler()` + `UseStatusCodePages()`.
- `ShopFlowApi : WebApplicationFactory<Program>`, môi trường `Testing` (không connection string → adapter in-memory). Đổi service
  cho một test: `factory.WithWebHostBuilder(b => b.ConfigureServices(…))`. Test crash dùng read model ném exception chứa
  "password … db-prod-01" và kiểm tra body **không** chứa chuỗi đó.

```powershell
dotnet test   # solution: 283 test xanh
```

## 💥 Break & Fix

1. "Map DTO mất công, Order có đủ hết rồi":
   ```csharp
   private static async Task<IResult> GetOrder(Guid id, IOrderRepository orders, CancellationToken ct) =>
       await orders.GetAsync(new OrderId(id), ct) is { } order ? TypedResults.Ok(order) : Results.NotFound();
   ```
2. `dotnet test` → **4 test đỏ**:
   - `An_order_is_exposed_as_its_DTO_and_nothing_else`: JSON như mục 🔍 (`domainEvents`, `status: 1`, `{"value": …}`);
   - `An_unknown_order_is_a_404_problem`: 404 không có `code`;
   - `Endpoints_never_touch_aggregates_repositories_or_EF`: endpoint phụ thuộc `Order`, `IOrderRepository`;
   - `A_crash_is_a_500_problem_that_leaks_nothing`: endpoint không còn đi qua read model.
3. **Fix:** endpoint chỉ gọi `IDispatcher`, trả DTO; lỗi luôn qua `ToProblem()`.
4. Thử thêm: comment dòng `AddExceptionHandler<…>` → crash test đỏ (`code` không phải `internal`).

## 🔭 Quan sát

```powershell
dotnet run --project src/ShopFlow.Api      # các request trong ShopFlow.Api.http, giờ dưới /api/v1
```

- Request "malformed input" → `application/problem+json` với `errors` theo field.
- `GET /api/v1/orders/{id-không-tồn-tại}` → 404 problem `order.not_found`.
- `GET /orders` (không version) → 404 problem: route cũ đã đổi. Trong thực tế, phải giữ alias hoặc thông báo trước cho client.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ.
- [ ] Kể ra được 3 nguồn lỗi và nơi xử lý từng nguồn.
- [ ] Giải thích `type`/`title`/`detail`/`status` của RFC 9457 và vì sao `detail` không chứa thông tin debug.
- [ ] Giải thích vì sao request contract tách khỏi command, và aggregate không bao giờ ra JSON.

## 🎤 Góc phỏng vấn

<details><summary>1. Có nên trả entity/aggregate trực tiếp từ API?</summary>

Không. Lộ chi tiết nội bộ (event, thuộc tính tính toán, wrapper VO, enum số), có thể vòng lặp tham chiếu hoặc lazy loading khi
serialize, và mọi refactor domain thành breaking change. Trả DTO/contract riêng.
</details>

<details><summary>2. Problem Details là gì? Vì sao dùng?</summary>

RFC 9457 (thay RFC 7807): định dạng lỗi chuẩn `application/problem+json` với `type`, `title`, `status`, `detail`, `instance` +
extension. Client xử lý mọi lỗi một kiểu; ASP.NET Core hỗ trợ sẵn (`AddProblemDetails`, `TypedResults.Problem`).
</details>

<details><summary>3. Xử lý exception toàn cục trong ASP.NET Core thế nào?</summary>

`IExceptionHandler` (đăng ký `AddExceptionHandler<T>`, chạy theo thứ tự, trả `true` nếu đã viết response) + `UseExceptionHandler()`.
Log đầy đủ phía server, trả 500 không chi tiết + traceId. Lỗi nghiệp vụ dự kiến không nên là exception (Result).
</details>

<details><summary>4. Versioning API thế nào?</summary>

URL segment (`/api/v1`), query string, header hoặc media type. Chỉ tăng version khi breaking. Giữ version cũ đến khi client chuyển
xong; thông báo deprecation (header `Sunset`/`Deprecation`).
</details>

<details><summary>5. Presentation layer trong Clean Architecture chứa gì?</summary>

Routing, binding, auth, mapping request → command, `Result` → HTTP, Problem Details, OpenAPI. Không nghiệp vụ, không truy cập dữ
liệu trực tiếp.
</details>

**Mẫu STAR:**
> **S:** Lỗi API không đồng nhất, 500 lộ connection string, suýt trả aggregate ra JSON. **T:** Chuẩn hoá lỗi, không rò rỉ, contract
> ổn định. **A:** Endpoint group mỏng dưới `/api/v1`; request contract riêng; Problem Details cho Result/exception/status code;
> `IExceptionHandler` không lộ chi tiết, có traceId; test contract bằng `WebApplicationFactory`; architecture test cấm endpoint
> chạm aggregate. **R:** Một định dạng lỗi duy nhất, không lộ nội bộ, mobile switch theo `code`.

## 📚 Đọc thêm

- ⭐ [Handle errors in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling) — `IExceptionHandler`, Problem Details, status code pages.
- ⭐ [RFC 9457 — Problem Details for HTTP APIs](https://datatracker.ietf.org/doc/html/rfc9457)
- [Minimal API route handlers — route groups, named endpoints](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/route-handlers)

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `UseExceptionHandler` ném lỗi lúc khởi động | Không có path/handler và chưa `AddProblemDetails` | `builder.Services.AddProblemDetails()` |
| Đăng ký `IExceptionHandler` mà không có tác dụng | Thiếu `app.UseExceptionHandler()` | Gọi middleware |
| Response 500 chứa `exception.Message` | Đưa message vào `detail` | Chỉ log; body chỉ có title chung + traceId |
| xUnit1056 "fixture must have a single public constructor" | Fixture `WebApplicationFactory` có nhiều constructor | Một constructor; đổi service bằng `WithWebHostBuilder` |
| Test API chạm DB local | Factory chạy ở môi trường Development (có connection string) | `UseEnvironment("Testing")` |
| JSON có `{"value": …}` | Serialize value object/aggregate | Trả DTO |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md) — 30 câu, đạt **≥ 25/30**.
