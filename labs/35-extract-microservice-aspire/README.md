# Lab 35 — Tách microservice + Aspire: "Black Friday: tách Inventory thành service riêng?"

> Module 5 · ~4–5 giờ · Yêu cầu: Lab 27 (modular monolith), Lab 29 (RabbitMQ + Wolverine), Lab 31 (saga), Lab 32–33
> (Inventory event-sourced) · Docker cho test integration và Aspire · Jira: `TECH-211`

## 🎫 Ticket

> **SF-3501** · Người báo: **anh Tuấn (Head of Engineering)** · Ưu tiên: **High**
>
> "Black Friday năm ngoái: màn hình kho và job kiểm kê của team Kho đọc Inventory liên tục, CPU của cả ShopFlow lên 95%,
> checkout chậm theo. Team Kho muốn deploy 3 lần/tuần, còn team Ordering chỉ deploy 1 lần/tuần và không muốn bị kéo theo.
> Đề xuất: **tách Inventory thành service riêng**, scale riêng, deploy riêng.
>
> Điều kiện:
> 1. Trả lời trước: **có nên tách không**? Chi phí là gì?
> 2. Nếu tách: Inventory **chết hoặc chậm** thì checkout **vẫn phải bán được**.
> 3. Contract giữa hai bên phải **có version**; Inventory đổi thì Ordering không vỡ âm thầm.
> 4. Dev chạy cả hệ thống bằng **một lệnh**, xem được log, trace, metric của cả hai service."
>
> Bình luận của chị Minh (Tech Lead): "Năm kia team bên cạnh tách 12 service một lúc, gọi HTTP dây chuyền
> Ordering → Inventory → Catalog. Một service chậm là cả checkout treo. Đừng lặp lại."

**Bạn sẽ học:**
- **Khi nào nên và không nên tách**: team, tải, nhịp deploy so với chi phí của hệ phân tán (MicroservicePremium, Monolith First).
- **Modular monolith → microservice**: nhờ Lab 27–33, tách Inventory **không sửa code Inventory**, chỉ thêm một **host** mới.
- **Database per service**: một PostgreSQL server, hai **database**, không connection string nào chạm được cả hai.
- **Design for failure**: timeout, circuit breaker, **không retry**, **fail open** cho một check vốn chỉ advisory.
- **Contract versioning**: contract HTTP trong `*.Contracts`, URL có version, **tolerant reader**, contract test.
- **Distributed transaction → saga**: saga Lab 31 chạy **qua process** bằng RabbitMQ mà không đổi một dòng.
- **.NET Aspire 17**: AppHost (Postgres, RabbitMQ, 3 service), service discovery, ServiceDefaults (OpenTelemetry, health), dashboard, test bằng `Aspire.Hosting.Testing`.

## 🔍 Vì sao vấn đề này xảy ra

### Tách service có giá: một lời gọi hàm thành một lời gọi mạng

Trong monolith, `inventory.FindShortagesAsync(...)` là một lời gọi hàm: không bao giờ timeout, không bao giờ "nửa thành
công". Qua mạng, mỗi lời gọi có thể **chậm**, **lỗi**, hoặc **thành công mà bạn không biết**. Mọi việc từng "miễn phí" giờ
phải làm: tìm địa chỉ service, theo dõi request qua hai process, migrate hai database, version contract, deploy hai thứ.
Fowler gọi đó là **MicroservicePremium**. Nó chỉ đáng trả khi có lý do thật: **team** độc lập, **tải** khác nhau, **nhịp
deploy** khác nhau. ShopFlow có cả ba cho Inventory. Đó là lý do ta tách **một** service, không phải mười hai.

### Gọi HTTP đồng bộ dây chuyền nhân rủi ro lên

Checkout gọi Inventory, Inventory gọi Catalog: checkout chỉ sống khi **cả ba** cùng sống. Nếu mỗi service đạt 99,9%, cả chuỗi
còn khoảng 99,7%. Tệ hơn, khi Inventory **chậm** (chứ không chết), mỗi request checkout giữ một thread và một connection
trong 100 giây (timeout mặc định của `HttpClient`). Hàng đợi dài ra, checkout cũng chậm theo, và sự cố lan ngược lên trên
(cascading failure). Đó chính là 💥 1.

### Một transaction không thể trải qua hai database

"Lưu đơn và giữ hàng trong cùng một transaction" chưa bao giờ có từ Lab 27. Lab 31 đã thay nó bằng **saga** (ReserveStock,
ReservationMade, compensation). Saga đó **không quan tâm** Inventory nằm ở đâu: lệnh đi qua RabbitMQ. Tách service chỉ đổi
**nơi** handler chạy.

### Đây là lúc modular monolith trả lại vốn

Nếu Ordering đọc bảng của Inventory, hoặc dùng chung DbContext, tách Inventory nghĩa là viết lại cả hai. Lab 27–33 đã dựng sẵn
các ranh giới: `IInventoryModule`, message contract, schema riêng, test kiến trúc. Nhờ vậy lần tách này chủ yếu là **cấu hình
deploy**.

## 🛠️ Giải quyết

```
                      Aspire AppHost (dotnet run)  ── dashboard: resources, logs, traces, metrics
   ┌──────────────────────────────────────────────────────────────────────────────────────────┐
   │  postgres ─┬─ db "shopflow"  ◄──────── api  (Bootstrapper: Ordering + Catalog + facade)  │
   │            └─ db "inventory" ◄──────── inventory (ShopFlow.Inventory.Service)            │
   │  rabbitmq  ◄── ReserveStock / ReservationMade… ──►  (saga Lab 31, không đổi)             │
   │  api ── HTTP POST /api/v1/inventory/availability (timeout 2s, breaker, fail open) ──► inventory │
   │  api ── YARP (Lab 34) ──► legacy                                                         │
   └──────────────────────────────────────────────────────────────────────────────────────────┘
```

### Bước 1: Module có host thứ hai (`ShopFlow.Inventory.Service`)

`src/Services/ShopFlow.Inventory.Service/Program.cs` chỉ có vài dòng ghép các phần đã có:

```csharp
builder.AddServiceDefaults();
var connectionString = builder.Configuration.GetConnectionString("inventorydb");
builder.Services.AddInventoryModule(connectionString);            // Lab 32–33, y nguyên
var messaging = new MessagingSettings(connectionString, builder.Configuration.GetConnectionString("rabbitmq"));
builder.UseWolverine(opts => opts.UseShopFlowMessaging(messaging).ConsumeInventoryCommands(messaging));   // Lab 31
...
app.MapGroup("/api/v1").MapInventoryEndpoints();
```

Phải dời hai thứ ra khỏi Bootstrapper, vì giờ có **hai host** cần chúng:
- `InventoryEndpoints` sang `ShopFlow.Inventory.Api` (endpoints thuộc về module, host nào cũng map được);
- `ErrorHttpMapping` + `UnexpectedExceptionHandler` sang `ShopFlow.BuildingBlocks.Web`.

Tách service là lúc bạn **phát hiện** cái gì đang được dùng chung.

Test `The_Inventory_service_does_not_know_Ordering` đi qua toàn bộ cây tham chiếu của service: không có `ShopFlow.Ordering.*`,
`ShopFlow.Catalog.*` hay `ShopFlow.Legacy`.

### Bước 2: Contract HTTP = `IInventoryModule` qua dây

`ShopFlow.Inventory.Contracts/InventoryHttpContract.cs`:

```csharp
public static class InventoryRoutes
{
    public const string Availability = "/api/v1/inventory/availability";
    public static string StockLevelOf(string sku) => $"/api/v1/inventory/{Uri.EscapeDataString(sku)}";
}
public sealed record AvailabilityRequest(IReadOnlyList<RequestedItem> Items);
public sealed record AvailabilityReply(IReadOnlyList<StockShortage> Shortages);
```

- **Published language**: record nguyên thuỷ trong `*.Contracts`, hai bên compile cùng một định nghĩa.
- **Version trong URL** (`/v1`, như Lab 19). Thay đổi breaking thì thêm `/v2` cạnh `/v1`, không sửa `/v1`.
- **Chỉ thêm field mới, không đổi hay bỏ field cũ.** Client là **tolerant reader**: chỉ đọc `shortages`, field lạ thì bỏ qua
  (test `A_field_the_service_adds_later_does_not_break_the_client`).
- **Contract test**: client thật của Ordering gọi service Inventory thật (in memory) (`The_client_and_the_service_agree_on_…`).
  Có test này mới bắt được 💥 2, vì tolerant reader làm một field bị đổi tên trông như "không thiếu gì cả".

Message contract (`ReserveStock`, `ReservationMade`…) giữ nguyên từ Lab 31. Kênh async đã có version và inbox, không cần làm gì thêm.

### Bước 3: Ordering gọi Inventory qua mạng, có phòng thủ (`RemoteInventory`)

`ShopFlow.Ordering.Infrastructure/Inventory/RemoteInventory.cs` là một **adapter** cho port cũ (`IInventoryModule`):

```csharp
services.AddHttpClient<IInventoryModule, RemoteInventory>(ClientName, http => http.BaseAddress = options.BaseAddress)
    .AddResilienceHandler("inventory-stock-check", pipeline => pipeline
        .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            { MinimumThroughput = 5, FailureRatio = 0.5, SamplingDuration = 30s, BreakDuration = 15s })
        .AddTimeout(TimeSpan.FromSeconds(2)));
```

| Chiến lược | Vì sao |
|---|---|
| **Timeout 2s** | Câu trả lời chậm cũng như không có câu trả lời; `HttpClient` mặc định chờ 100s |
| **Circuit breaker** (bọc ngoài timeout) | 50% lời gọi gần đây hỏng thì ngừng gọi 15s: service đang quá tải có thời gian hồi phục, checkout không phải chờ timeout ở mỗi request |
| **Không retry** | Retry một service đang quá tải là nhân tải của nó lên (retry storm). Check này có thể **bỏ qua** |
| **Fail open** | Không có câu trả lời thì coi như không thiếu hàng: đơn vẫn được tạo, và **reservation của saga** mới là quyết định thật (bị từ chối thì saga huỷ đơn) |

`GetStockLevelAsync` thì **không** fail open: ai hỏi số tồn là cần con số thật, bịa ra một con số là nói dối.

**Một code base, hai cách deploy** (`Bootstrapper/InventoryDeployment.cs`):
- Không có `Inventory:BaseAddress`: Inventory chạy trong process (monolith, như Lab 33–34).
- Có `Inventory:BaseAddress`: `AddRemoteInventory`; process này **không** consume `inventory.commands` và **không** map
  `/api/v1/inventory/*` (service tự phục vụ).

Ứng dụng **từ chối khởi động** trong hai trường hợp:
- remote mà không có RabbitMQ: local queue của Wolverine không đi qua được process khác, nên saga không bao giờ tới được Inventory;
- remote mà `Strangler:Stock = New`: stock gate của Lab 34 giữ hàng **trong process**.

Lỗi lúc start thì ồn ào, lỗi ở đơn đầu tiên thì âm thầm. Chọn cái ồn ào.

### Bước 4: Database per service, và thiết kế cho lúc hỏng

- **Một server, hai database** (`shopflow`, `inventory`). Test `Each_service_has_its_own_database`: database của Ordering
  không có schema `inventory`, và ngược lại.
- Test `While_Inventory_is_down_the_checkout_still_takes_orders_and_the_reservation_waits_in_the_queue`:
  1. Tắt service Inventory: không có HTTP, không có consumer.
  2. Đặt đơn: **201**, vì check fail open; `ReserveStock` nằm **bền** trong queue RabbitMQ.
  3. Bật lại một instance mới trên cùng database và broker: nó consume queue, và hàng được giữ.

  Đây là lý do saga dùng **messaging** chứ không dùng HTTP: một service chết không làm mất việc, việc chỉ **chờ**.
- Test `An_order_placed_in_the_API_is_reserved_by_the_Inventory_service_through_RabbitMQ`: check đi qua HTTP (đếm được),
  reservation đi qua RabbitMQ.

### Bước 5: Aspire 17: AppHost, ServiceDefaults, dashboard

`src/Aspire/ShopFlow.AppHost/AppHost.cs` là kiến trúc dưới dạng code:

```csharp
var postgres = builder.AddPostgres("postgres");
var ordering = postgres.AddDatabase("shopflow");
var inventoryDb = postgres.AddDatabase("inventorydb", databaseName: "inventory");   // tên resource là duy nhất
var rabbitMq = builder.AddRabbitMQ("rabbitmq").WithManagementPlugin();

var inventory = builder.AddDotnetProject("inventory", "../../Services/ShopFlow.Inventory.Service/ShopFlow.Inventory.Service.csproj")
    .WithReference(inventoryDb).WaitFor(inventoryDb).WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithHttpHealthCheck("/health");
var legacy = builder.AddDotnetProject("legacy", "../../Legacy/ShopFlow.Legacy/ShopFlow.Legacy.csproj");

builder.AddDotnetProject("api", "../../ShopFlow.Bootstrapper/ShopFlow.Bootstrapper.csproj")
    .WithReference(ordering).WaitFor(ordering).WithReference(rabbitMq).WaitFor(rabbitMq)
    .WithReference(inventory).WaitFor(inventory).WithEnvironment("Inventory__BaseAddress", "http://inventory")
    .WithReference(legacy).WithEnvironment("Strangler__LegacyBaseAddress", "http://legacy")
    .WithEnvironment("Strangler__Stock", "Legacy")
    .WithHttpHealthCheck("/health");
```

- **Aspire 17** (MIT, cần .NET 10): AppHost dùng `Microsoft.NET.Sdk` cùng hai package `Aspire.Hosting.AppHost` và
  `Aspire.Hosting.Dotnet`. `Aspire.AppHost.Sdk` đã obsolete (warning ASPIRE012), `AddProject<Projects.X>` cũng obsolete
  (thay bằng `AddDotnetProject(name, path)`).
- `WithReference(db)` inject `ConnectionStrings__shopflow` / `ConnectionStrings__inventorydb` / `ConnectionStrings__rabbitmq`.
  `WithReference(inventory)` inject `services__inventory__http__0`, nên `http://inventory` được service discovery resolve.
- `WaitFor(x)` chờ resource **healthy**. Với project, healthy nghĩa là `/health` trả lời OK (`WithHttpHealthCheck`).
- `ShopFlow.ServiceDefaults` (`AddServiceDefaults()`):
  - OpenTelemetry: logs, metrics (AspNetCore, HttpClient, Runtime), traces (AspNetCore, HttpClient, cùng source **Wolverine**
    và **Marten**: một trace đi theo đơn hàng từ HTTP qua outbox, RabbitMQ, vào service Inventory);
  - health checks; service discovery cho mọi `HttpClient`.
  - Exporter OTLP chỉ bật khi có `OTEL_EXPORTER_OTLP_ENDPOINT` (Aspire đặt biến này).
  - `/health` và `/alive` chỉ map trong **Development**.
  - **Không** gắn `AddStandardResilienceHandler` cho mọi client. Mỗi client cần một chính sách riêng: proxy YARP của Lab 34
    mà retry một POST đã forward là tạo đơn trùng trong app cũ.

### Bước 6: Test

| Test | Kiểm tra gì |
|---|---|
| `RemoteInventoryTests` (8, nhanh) | contract availability và stock level với service thật; tolerant reader; service chậm thì trả lời trong < 5s; service chết thì fail open; circuit mở sau 5 lỗi; không retry; stock level không fail open |
| `DeploymentTests` (5, nhanh) | mặc định là monolith; service phục vụ cùng endpoint; remote mà không có broker thì không start; remote cùng `Stock=New` thì không start; service không biết Ordering |
| `TwoServicesTests` (4, Docker) | đơn qua API được giữ hàng bởi service qua RabbitMQ; check HTTP vẫn từ chối hàng thiếu rõ ràng (409); database riêng; API không còn endpoint inventory |
| `InventoryDowntimeTests` (1, Docker) | Inventory chết: checkout vẫn nhận đơn, reservation chờ trong queue |
| `AppHostTests` (1, Docker + Aspire) | chạy **toàn bộ AppHost** (container + 3 project) bằng `DistributedApplicationTestingBuilder`, đặt đơn, chờ Inventory giữ hàng |

Có thêm một sửa nhỏ: `WolverineOutboxTests` dùng `TrackActivity(30s)` thay vì mặc định 5s. Test
`Inventory_handles_a_command_delivered_twice_only_once` có lúc đỏ khi chạy cả suite, vì chuỗi cascade của nó chạy quá 5s trên
máy đang bận.

### `start/`: bạn làm gì

`start/` = `solution/` cộng 5 `// TODO Lab 35`. Build xanh, **6** test nhanh đỏ; TODO 5 chỉ lộ ra ở test Aspire (Docker).

1. `InventoryEndpoints`: map `POST /availability`.
2. `RemoteInventoryRegistration`: pipeline circuit breaker + timeout.
3. `RemoteInventory.FindShortagesAsync`: fail open khi Inventory không trả lời.
4. `InventoryDeployment`: remote mà không có broker thì từ chối start.
5. `AppHost.cs`: API dùng service Inventory (`WithReference(inventory)` + `Inventory__BaseAddress`).

## ⚖️ So sánh phương án

### Có nên tách không?

| Lý do | Tách? |
|---|---|
| Team riêng, nhịp deploy riêng (Kho 3 lần/tuần, Ordering 1 lần/tuần) | ✅ lý do thật |
| Tải khác hẳn (màn hình kho, kiểm kê đọc liên tục) | ✅, nhưng thử trước: read replica, cache, projection (Lab 33) |
| "Microservices hiện đại hơn", "dễ scale hơn" chung chung | ❌ |
| Ranh giới chưa ổn định, model còn đổi hàng tuần | ❌ sửa ranh giới trong monolith rẻ hơn nhiều (Monolith First) |
| Team nhỏ (< 1 team cho mỗi service) | ❌ MicroservicePremium ăn hết thời gian |

ShopFlow chọn: tách **chỉ Inventory**, và giữ **chế độ monolith** như một cấu hình. Quay lại chỉ cần bỏ `Inventory:BaseAddress`.

### Đồng bộ (HTTP) hay bất đồng bộ (messaging)?

| | HTTP đồng bộ | Messaging (RabbitMQ) |
|---|---|---|
| Ai cần câu trả lời ngay | Checkout: "còn hàng không?" (advisory) | Không ai: saga chờ reply |
| Service kia chết | Phải có timeout/breaker/fallback | Việc chờ trong queue, không mất |
| Coupling thời gian | Cả hai phải sống cùng lúc | Không |
| Lab này dùng cho | `availability`, `stock level` | `ReserveStock`, `ConfirmReservation`, `ReleaseStock` |

Quy tắc: **quyết định** (giữ hàng) đi qua messaging; HTTP chỉ dùng cho câu hỏi có thể **bỏ qua** khi không có câu trả lời.

### Fail open hay fail closed?

| | Fail open (lab này) | Fail closed |
|---|---|---|
| Inventory chết | Vẫn bán; vài đơn có thể bị saga huỷ sau đó | Không bán được gì |
| Hợp khi | Check chỉ là advisory, có bước sau quyết định | Check là quyết định cuối (thanh toán, chống gian lận) |

### Resilience: standard handler hay pipeline riêng?

`AddStandardResilienceHandler` (Microsoft) có 5 lớp: rate limiter, total timeout 30s, retry 3 lần, circuit breaker
(10%, min throughput 100), attempt timeout 10s. Mặc định này **hợp lý cho đọc dữ liệu**, nhưng không hợp với check checkout:
- 30s là quá lâu;
- retry làm tải tăng lên đúng lúc service yếu;
- min throughput 100 thì mở breaker quá muộn khi traffic thấp.

Dùng `AddResilienceHandler` để tự chọn. Mỗi client **một** handler.

### Contract versioning

| Thay đổi | Breaking? | Làm gì |
|---|---|---|
| Thêm field optional vào reply | Không (tolerant reader) | Thêm thẳng vào `/v1` |
| Đổi tên / bỏ field, đổi kiểu | **Có** | `/v2` song song, client chuyển dần, rồi bỏ `/v1` |
| Thêm field **bắt buộc** vào request | **Có** | `/v2`, hoặc cho field là optional với giá trị mặc định |

Contract test (client thật chạy với service thật) là lưới an toàn. Ở quy mô lớn hơn có consumer-driven contract (Pact): mỗi
consumer công bố kỳ vọng của mình, provider chạy chúng trong CI.

### Aspire hay docker-compose?

| | docker-compose | Aspire AppHost |
|---|---|---|
| Hạ tầng (Postgres, RabbitMQ) | ✅ | ✅ |
| Chạy project .NET, inject connection string, service discovery | Tự viết | ✅ (`WithReference`) |
| Dashboard log/trace/metric | Tự dựng (Jaeger, Grafana…) | ✅ có sẵn |
| Test cả hệ thống | Tự viết | `Aspire.Hosting.Testing` |
| Deploy production | Không | Có publisher (Docker Compose, Kubernetes, Azure). Lab chỉ dùng cho dev |

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên bản copy của `solution/` (project `ShopFlow.Microservices.Tests`, 13 test nhanh).

**Kịch bản 1 (từ SPEC): "giờ nó chỉ là một lời gọi HTTP".** Bỏ pipeline resilience và bỏ fallback, chỉ còn `AddHttpClient` trơn:

```
total: 13, failed: 4
RemoteInventoryTests.A_slow_Inventory_does_not_hold_the_checkout_hostage        (20s 049ms)  watch.Elapsed
RemoteInventoryTests.After_repeated_failures_the_circuit_opens_and_Inventory_is_left_alone
RemoteInventoryTests.An_Inventory_that_is_down_lets_the_order_through_to_the_reservation
RemoteInventoryTests.The_client_does_not_retry_a_struggling_service
```

Inventory trả lời sau 20s, và checkout chờ đủ 20s (đến 100s nếu chậm hơn). Inventory chết thì checkout trả **500**. Đây đúng là
tình huống "một service chậm kéo sập checkout": từ giờ availability của checkout bằng availability của Inventory. Nếu
Inventory lại gọi Catalog đồng bộ, rủi ro nhân thêm một lần nữa.

**Kịch bản 2: đổi tên field trong `/v1`.** Service trả `{ "missing": [...] }` thay vì `{ "shortages": [...] }` ("đọc hay hơn"):

```
total: 13, failed: 1
RemoteInventoryTests.The_client_and_the_service_agree_on_the_availability_contract
  await inventory.FindShortagesAsync([IP16-PRO-1TB × 5, CASE-01 × 1]) should be [IP16-PRO-1TB 5/2] but was []
```

Client **không lỗi**. Tolerant reader không thấy `shortages` nên trả về `[]`, tức là "**còn đủ hàng**". Checkout ngừng chặn đơn
thiếu hàng mà không có một dòng log lỗi nào. Mọi test trong monolith vẫn xanh, vì ở đó không có dây nào để đứt. Chỉ contract
test mới bắt được. Đổi tên là thay đổi **breaking**: phải ra `/v2`.

**Kịch bản 3: "resilience" = retry 3 lần.** Thêm `AddRetry(MaxRetryAttempts = 3)` vào pipeline:

```
total: 13, failed: 2
RemoteInventoryTests.The_client_does_not_retry_a_struggling_service              failing.Calls (4 thay vì 1)
RemoteInventoryTests.After_repeated_failures_the_circuit_opens_and_Inventory_is_left_alone   failing.Calls
```

Mỗi check thành **4 request** gửi tới một service đã quá tải. Black Friday x4. Retry chỉ hợp với lỗi **thoáng qua** của một
service **khoẻ**, và chỉ cho request idempotent.

## 🔭 Quan sát

1. Docker đang chạy (Rancher Desktop). Không cần `docker compose`: Aspire tự tạo container.
2. Chạy AppHost:

   ```powershell
   dotnet run --project labs/35-extract-microservice-aspire/solution/src/Aspire/ShopFlow.AppHost
   ```

   Lần đầu Aspire tải CLI bundle qua NuGet, **trust dev certificate**, và kéo image `postgres` và `rabbitmq`. Mở link
   Dashboard in ra console (`http://localhost:15035/login?t=…`).
3. Trong tab **Resources**: `postgres` (cùng `shopflow`, `inventorydb`), `rabbitmq`, `inventory`, `legacy`, `api`. Thứ tự
   start theo `WaitFor`.
4. Đặt một đơn qua API (cổng 5090):

   ```powershell
   $order = '{"customerId":"0193f0aa-0000-7000-8000-000000000002","lines":[{"sku":"APP-PRO2","quantity":2,"unitPrice":6000000}]}'
   Invoke-RestMethod -Method Post -Uri http://localhost:5090/api/v1/orders -ContentType application/json -Body $order
   ```

5. Vài giây sau, xem tồn kho **ở service Inventory** (cổng 5091). API không còn route này nữa (404):

   ```powershell
   Invoke-RestMethod http://localhost:5091/api/v1/inventory/APP-PRO2
   ```

6. Tab **Traces**: tìm trace `POST /api/v1/orders` của `api`. Trong đó phải có span HTTP `POST /api/v1/inventory/availability`
   sang `inventory`. Các span của Wolverine (gửi và nhận `ReserveStock`, `ReservationMade`) nằm cùng trace hay ở trace riêng
   tuỳ cách Wolverine nối context qua RabbitMQ. Hãy tự xem và ghi lại: đó là câu hỏi đầu tiên khi debug hệ phân tán.
7. Bấm **Stop** cho `inventory` trong dashboard, rồi đặt đơn: vẫn 201 (log `api` có warning "Inventory did not answer…").
   Bấm **Start** lại: `reserved` tăng lên khi queue được xử lý.
8. Ctrl+C trong console AppHost: Aspire dừng project và xoá container.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/35-extract-microservice-aspire/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/35-extract-microservice-aspire/solution/ShopFlow.slnx
```

- Không Docker: **700/700** xanh.
- Có Docker (Testcontainers + Aspire): **758/758** xanh.
- `start/`: build xanh, **6** test nhanh đỏ (5 TODO; TODO 5 chỉ lộ ra ở test Aspire).

## 🎤 Góc phỏng vấn

**1. Khi nào nên tách một microservice?**
Khi có lý do tổ chức hoặc vận hành thật: một team riêng sở hữu nó, nhịp deploy khác, tải khác hẳn, hoặc yêu cầu bảo mật/công
nghệ riêng. Không tách vì "hiện đại". Cái giá là hệ phân tán: lỗi mạng, consistency, vận hành, observability.

**2. Monolith First là gì? Modular monolith giúp gì khi tách?**
Fowler: hầu hết hệ microservices thành công đều bắt đầu từ monolith, vì ranh giới đúng chỉ rõ ra theo thời gian. Modular monolith
cho ta ranh giới đó **trước khi** trả giá phân tán. Lúc tách, ta chỉ thêm host mới, như Inventory ở lab này.

**3. Database per service nghĩa là gì? Khó ở đâu?**
Mỗi service sở hữu dữ liệu của nó; service khác chỉ hỏi qua API hoặc message. Khó ở chỗ: không JOIN được, không có transaction
chung. Thay bằng saga, projection hoặc read model, và eventual consistency.

**4. Làm sao thay distributed transaction?**
Saga: chuỗi bước local, mỗi bước có compensation. Lab 31 orchestrate bằng process manager qua RabbitMQ. Tách service không đổi
saga, chỉ đổi nơi handler chạy. Tránh 2PC: chậm, khoá lâu, không có trên phần lớn broker.

**5. Gọi HTTP đồng bộ giữa services có rủi ro gì? Phòng thủ thế nào?**
Coupling thời gian và cascading failure: service chậm làm caller chậm theo. Phòng thủ: timeout ngắn, circuit breaker, bulkhead
(giới hạn concurrency), fallback/fail open nếu nghiệp vụ cho phép, cache. Tốt nhất là chuyển **quyết định** sang messaging.

**6. Circuit breaker hoạt động thế nào?**
Ba trạng thái. Closed: gọi bình thường, đếm lỗi. Open: tỉ lệ lỗi vượt ngưỡng (với đủ throughput) thì từ chối ngay, không gọi.
Half-open: hết break duration thì cho thử một ít request; thành công thì về Closed, lỗi thì lại Open.

**7. Vì sao retry có thể làm sự cố tệ hơn?**
Service quá tải nhận thêm N lần request (retry storm). Retry chỉ dành cho lỗi thoáng qua, cho request idempotent, có backoff
và jitter, và đặt **trong** circuit breaker. Với check advisory, bỏ qua tốt hơn retry.

**8. Version contract giữa services thế nào?**
Chỉ thêm, không đổi; tolerant reader ở consumer; thay đổi breaking thì ra version mới song song (URL `/v2`, message type mới).
Contract test hoặc consumer-driven contract (Pact) trong CI. Tolerant reader che lỗi đổi tên field, nên contract test là bắt buộc.

**9. .NET Aspire là gì? Nó không phải là gì?**
Lớp orchestration và observability code-first cho dev: AppHost mô tả resource và quan hệ, inject connection string, service
discovery, dashboard OpenTelemetry, test toàn hệ thống. Nó không phải runtime production; production dùng publisher (Kubernetes,
Azure Container Apps, Docker Compose).

**10. Observability trong hệ phân tán cần gì?**
Distributed tracing (trace id truyền qua HTTP header và message header), log có correlation, metric (latency, error rate,
queue depth), health check (live và ready). Thiếu tracing thì không biết đơn hàng chết ở service nào.

**11. Service discovery giải quyết gì?**
Gọi service theo **tên** thay vì địa chỉ cứng. Địa chỉ do orchestrator cấp (Aspire: `services__inventory__http__0`;
Kubernetes: DNS của Service), nên scale, đổi port, đổi môi trường không phải sửa code.

## 📚 Đọc thêm

- ⭐ [Microservices — James Lewis & Martin Fowler](https://martinfowler.com/articles/microservices.html) (2014) — 9 đặc
  điểm (componentization via services, organized around business capabilities, smart endpoints & dumb pipes, decentralized
  data management, design for failure…).
- ⭐ [Monolith First — Martin Fowler](https://martinfowler.com/bliki/MonolithFirst.html) (2015) — hệ microservices thành công
  thường bắt đầu từ monolith; ranh giới khó vẽ trước; MicroservicePremium.
- ⭐ [What is Aspire?](https://aspire.dev/get-started/what-is-aspire/) — orchestration + observability code-first, MIT;
  `AddDotnetProject`, `aspire run`.
- [What is the AppHost?](https://aspire.dev/get-started/app-host/) — `AddPostgres().AddDatabase()`, `WithReference`, `WaitFor`.
- [C# Service Defaults](https://aspire.dev/get-started/csharp-service-defaults/) — OpenTelemetry, health checks (chỉ
  Development), service discovery, OTLP khi có `OTEL_EXPORTER_OTLP_ENDPOINT`.
- [Write your first test — Aspire](https://aspire.dev/testing/write-your-first-test/) — `DistributedApplicationTestingBuilder`,
  `CreateHttpClient`, `WaitForResourceHealthyAsync`; không mock DI được vì app chạy ở process khác.
- [What's new in Aspire 17.0](https://aspire.dev/whats-new/aspire-17/) — tối thiểu .NET 10; `Aspire.AppHost.Sdk` obsolete
  (ASPIRE012); `AddProject` obsolete, dùng `AddDotnetProject`.
- ⭐ [Build resilient HTTP apps — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) —
  `AddStandardResilienceHandler` (5 lớp, mặc định), `AddResilienceHandler` cho pipeline riêng, tắt retry cho method không an toàn.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Cannot add resource … with name 'inventory' because … PostgresDatabaseResource with that name already exists` | Tên resource Aspire là duy nhất (không phân biệt hoa thường) | `AddDatabase("inventorydb", databaseName: "inventory")` |
| Warning `ASPIRE012` / `CS0618 AddProject` | Cú pháp AppHost cũ (Aspire ≤ 13) | `Microsoft.NET.Sdk` + `Aspire.Hosting.AppHost` + `Aspire.Hosting.Dotnet`, `AddDotnetProject(name, path)` |
| API start lỗi "no message broker" | `Inventory:BaseAddress` có mà `ConnectionStrings:RabbitMq` không | Cấu hình RabbitMQ (Aspire: `WithReference(rabbitMq)`) |
| Đơn được tạo nhưng không bao giờ được giữ hàng | Service Inventory không consume `inventory.commands` (chưa chạy, sai broker) | Xem queue trong RabbitMQ management; message chờ, không mất |
| Checkout treo vài chục giây khi Inventory chậm | Không có timeout / breaker (💥 1) | `AddResilienceHandler` + fail open cho check advisory |
| Checkout ngừng chặn đơn thiếu hàng, không có lỗi | Contract đổi tên field, tolerant reader đọc ra rỗng (💥 2) | `/v2` cho thay đổi breaking; contract test |
| `CS0433 Program exists in both …` trong test | Test tham chiếu hai web app | `Aliases="inventory"` + `extern alias inventory;` |
| `/health` 404 | Không ở Development (`MapDefaultEndpoints` chỉ map ở Development) | Chạy với `ASPNETCORE_ENVIRONMENT=Development` (AppHost tự đặt) |
| Container còn sót sau khi kill AppHost | Dừng không graceful (đóng terminal, kill process) | Ctrl+C; nếu sót: `docker ps` rồi `docker rm -f` đúng container `postgres-…` / `rabbitmq-…` |
| `TrackActivity` timeout khi chạy cả suite | Mặc định 5s, cascade chạy lâu hơn khi máy bận | `TrackActivity(TimeSpan.FromSeconds(30))` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
