# Lab 29 — Messaging qua RabbitMQ với Wolverine: "Kho lúc thì sót đơn, lúc thì trừ hai lần"

> Module 4 · ~4–5 giờ · Yêu cầu: Lab 28, Docker (Postgres + RabbitMQ) · Jira: `TECH-205`

## 🎫 Ticket

> **SF-2905** · Người báo: **Hùng (Trưởng kho)** · Ưu tiên: **High**
>
> "Từ khi có outbox, kho không còn sót đơn. Nhưng hôm qua deploy lúc 14:00, đơn đặt 14:00–14:05 tới kho **trễ 5 phút**. Còn tuần
> trước, sau khi bạn Tú 'gửi lại cho chắc' một loạt event bằng tay, **3 chiếc iPhone bị giữ cho đơn đã huỷ**."
>
> Bình luận của Tú (dev Ordering): "Relay tự viết của mình poll 2 giây một lần, chạy chung process với API. Deploy là nó dừng. Retry,
> thứ tự, dead letter, giám sát… cái gì cũng tự viết. Team Shipping sắp nghe event của Ordering, rồi tới Analytics. Mình không muốn mỗi
> team lại viết một relay."
>
> Bình luận của chị Minh (Tech Lead): "Đưa event qua **message broker** (RabbitMQ). Dùng thư viện có sẵn outbox/inbox, retry và
> dead-letter: **Wolverine** (MIT). Yêu cầu:
> 1. Vẫn giữ đảm bảo của Lab 28: đơn đã commit thì chắc chắn tới kho; đơn không commit thì không bao giờ tới.
> 2. Lỗi tạm thời (xung đột version) được **retry**; message lỗi mãi thì vào **dead-letter queue**, không retry vô hạn, không mất.
> 3. Nhận trùng vẫn chỉ trừ kho **một lần**, kể cả khi ai đó gửi lại bằng tay.
> 4. Domain và Application **không biết** RabbitMQ hay Wolverine tồn tại."

**Bạn sẽ học:**
- **RabbitMQ**: exchange, queue, binding, fanout; ack và redelivery; dead-letter.
- **Wolverine**: message handler, **durable outbox/inbox** với EF Core + PostgreSQL, retry policy, dead-letter queue, tracked session để test.
- **Versioning message contract**: tên kiểu trên dây, tolerant reader, thêm field được, đổi tên/xoá field thì không.
- So sánh **outbox tự viết (Lab 28)** với **outbox của Wolverine**.

## 🔍 Vì sao vấn đề này xảy ra

### Lab 28 đúng, nhưng là "đồ tự chế"

Outbox của Lab 28 giải quyết dual-write. Nhưng nhìn lại những gì ta phải tự viết và tự vận hành:

| Việc | Lab 28 tự làm | Hệ quả |
|---|---|---|
| Đọc outbox | `PeriodicTimer` 2 giây | Độ trễ tối thiểu ~2 s; poll database liên tục |
| Gửi | Gọi thẳng handler trong cùng process | Không có broker: Kho phải chạy **cùng** process với Ordering |
| Retry | Đếm `Attempts`, dừng ở `MaxAttempts` | Không có cooldown, không phân biệt lỗi tạm thời và lỗi vĩnh viễn |
| Message lỗi mãi | Nằm lại trong bảng với `LastError` | Không có công cụ xem lại / gửi lại; chặn luôn các message sau |
| Nhiều subscriber | Một subscriber lỗi → relay gửi lại cho **tất cả** | Subscriber khoẻ cũng nhận trùng |
| Thêm subscriber mới | Đăng ký handler trong cùng app | Không thể là một service khác |

Cái thiếu cơ bản là **broker**: một nơi giữ message **độc lập** với process gửi và process nhận. Có broker thì Shipping, Analytics chỉ
cần bind queue của mình, Ordering không cần biết họ tồn tại.

### Có broker rồi, vẫn còn dual-write ở mép

Gửi lên RabbitMQ là một lần ghi **ngoài** database. "Commit đơn rồi gửi lên RabbitMQ" lại là dual-write của Lab 28, chỉ đổi chỗ ghi
thứ hai từ bus trong process sang broker. Vì vậy vẫn cần outbox. Wolverine làm đúng việc đó: lưu envelope vào database **trong cùng
transaction**, gửi sau khi commit, gửi lại tới khi broker nhận.

### At-least-once vẫn là at-least-once

RabbitMQ giao lại một message khi consumer chết trước khi ack. Wolverine retry message lỗi. Outbox của Wolverine gửi lại nếu chưa ghi
nhận đã gửi. Người vận hành có thể "replay" message trong dead-letter queue. **Mọi đường đều có thể giao trùng.** Inbox của Wolverine
chỉ bỏ bản sao có **cùng envelope id**. Một lần gửi lại bằng tay, hoặc một lần publish lại cùng event, là **envelope mới**. Ticket
SF-2905 dòng "3 iPhone bị giữ" chính là trường hợp đó. Consumer vẫn phải idempotent **theo nghiệp vụ** (inbox `EventId` của Lab 28).

## 🛠️ Giải quyết

Kiến trúc sau lab này:

```
                 ┌──────────── PostgreSQL (shopflow) ─────────────┐
POST /orders ──► │ ordering."Orders"  +  wolverine.wolverine_outgoing_envelopes │  ← MỘT transaction
                 └────────────────────────────────────────────────┘
                              │ sau commit: Wolverine gửi (retry tới khi được)
                              ▼
                 RabbitMQ  exchange "ordering.events" (fanout)
                              │ binding
                              ▼
                 queue "inventory.ordering-events"  ──(lỗi mãi)──► "wolverine-dead-letter-queue"
                              │
                              ▼  durable inbox (wolverine_incoming_envelopes) + retry policy
                 ReserveStockWhenOrderPlaced / ReleaseStockWhenOrderCancelled
                              │  inbox nghiệp vụ inventory."InboxMessages" (Lab 28)
                              ▼
                 inventory."StockItems"
```

### Bước 1: Chọn phiên bản Wolverine (đã kiểm tra NuGet 2026-12-16)

| Package | Version | Ghi chú |
|---|---|---|
| `WolverineFx`, `.RabbitMQ`, `.EntityFrameworkCore`, `.Postgresql`, `.RuntimeCompilation` | **6.68.4** | MIT, phát hành 2026-12-12 |

Bản mới nhất là **7.1.1** (2026-12-14). Nhưng `WolverineFx.Postgresql 7.x` kéo `Weasel.Postgresql 10.x` → **Npgsql 11** → cần
`Microsoft.Extensions.*` 11. Repo pin .NET 10 LTS với EF Core 10 / Npgsql 10, nên restore báo `NU1605` (package downgrade). Dòng **6.68.x**
dùng Weasel 9.x (Npgsql ≥ 9.0.4) nên chạy cùng Npgsql 10.0.4 và EF Core 10. Bài học thực tế: **chọn version theo cả cây dependency**,
không chỉ theo số mới nhất.

### Bước 2: Một building block cho messaging, ngoài Domain và Application

Project mới `ShopFlow.BuildingBlocks.Messaging` (chỉ Infrastructure và Bootstrapper tham chiếu):

```csharp
public sealed record MessagingSettings(string? PostgresConnectionString = null, string? RabbitMqConnectionString = null);

public static WolverineOptions UseShopFlowMessaging(this WolverineOptions opts, MessagingSettings settings)
{
    opts.Discovery.DisableConventionalDiscovery();                 // handler được include TƯỜNG MINH
    opts.CodeGeneration.TypeLoadMode = TypeLoadMode.Dynamic;       // sinh code lúc chạy (lab); production: Static
    opts.ServiceLocationPolicy = ServiceLocationPolicy.AlwaysAllowed;
    opts.Durability.Mode = DurabilityMode.Solo;                    // một node (modular monolith)

    if (settings.PostgresConnectionString is { } postgres)
    {
        opts.PersistMessagesWithPostgresql(postgres, "wolverine");  // bảng envelope ở schema "wolverine"
        opts.UseEntityFrameworkCoreTransactions();
        opts.Policies.UseDurableOutboxOnAllSendingEndpoints();
        opts.Policies.UseDurableInboxOnAllListeners();
        opts.Policies.UseDurableLocalQueues();
    }
    if (settings.RabbitMqConnectionString is { } rabbit)
        opts.UseRabbitMq(new Uri(rabbit)).AutoProvision();          // tự khai báo exchange, queue, binding

    opts.Policies.OnException<ConcurrencyConflictException>()
        .RetryWithCooldown(TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(250));
    opts.Policies.OnAnyException()                                  // hết lượt → dead-letter queue
        .RetryWithCooldown(TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(1));
    return opts;
}
```

Ba điểm đáng chú ý:
- **`DisableConventionalDiscovery()`**: mặc định Wolverine coi mọi class public tên `…Handler` là message handler. Ordering có
  `CheckoutCartHandler`, `PlaceOrderHandler`… (handler của mediator Lab 14). Ta không muốn chúng thành message handler.
- **`ServiceLocationPolicy`**: Wolverine 6 mặc định **cấm** service location khi sinh code (muốn sinh `new Handler(new Repo(db))`).
  Module của ta giấu adapter (`internal`, đăng ký bằng lambda), nên lần đầu chạy test ném `InvalidServiceLocationException`. Ta cho
  phép tường minh, có comment giải thích.
- Không có connection string RabbitMQ → Wolverine dùng **local queue** trong process. Cùng handler, cùng retry policy. Test nhanh chạy
  được mà không cần Docker.

### Bước 3: Ordering publish qua outbox của Wolverine

`EfUnitOfWork` bỏ bảng `OutboxMessages` tự viết, dùng `IDbContextOutbox`:

```csharp
var raised = /* pull domain events BEFORE saving */;

outbox.Enroll(db);                                            // outbox dùng connection + transaction của DbContext
foreach (var integrationEvent in integrationEvents.ToIntegrationEvents(raised))
    await outbox.PublishAsync(integrationEvent);              // lưu envelope, CHƯA gửi

await outbox.SaveChangesAndFlushMessagesAsync(MultiFlushMode.AllowMultiples, ct);   // COMMIT rồi mới gửi
await events.DispatchAsync(raised, ct);
```

- `SaveChangesAndFlushMessagesAsync` commit đơn **và** envelope trong một transaction, **sau đó** mới đẩy envelope cho sender.
- `MultiFlushMode.AllowMultiples`: mặc định (`OnlyOnce`) bỏ qua lần flush thứ hai trên cùng outbox scoped. Một handler domain event có
  thể gọi `SaveChangesAsync` lần nữa trong cùng request (unit of work lồng), nên ta cho phép nhiều lần.
- Không gọi `modelBuilder.MapWolverineEnvelopeStorage()`: Wolverine ghi envelope bằng connection/transaction của DbContext (thêm vài
  round-trip). Map vào model thì EF batch được lệnh, đổi lại DbContext của module "biết" bảng của Wolverine.
- Migration `RetireHandWrittenOutbox` xoá bảng `ordering."OutboxMessages"`. Bảng của Wolverine do Wolverine (Weasel) tạo lúc khởi động,
  **không** qua EF migration. Lưu ý vận hành: chỉ deploy khi relay cũ đã gửi hết các dòng còn `ProcessedAt IS NULL`.

Ordering khai báo **mình publish đi đâu**, không cần biết ai nghe:

```csharp
// ShopFlow.Ordering.Contracts
public static class OrderingTopology { public const string EventsExchange = "ordering.events"; }

// Ordering.Infrastructure/Messaging/OrderingMessaging.cs
opts.PublishMessage<OrderPlacedIntegrationEvent>().ToRabbitExchange(OrderingTopology.EventsExchange);
opts.PublishMessage<OrderCancelledIntegrationEvent>().ToRabbitExchange(OrderingTopology.EventsExchange);
```

Exchange mặc định là **fanout**: mọi queue bind vào đều nhận một bản sao. Shipping muốn nghe? Bind queue `shipping.ordering-events`.

### Bước 4: Inventory nghe queue của chính nó

```csharp
public const string OrderingEventsQueue = "inventory.ordering-events";

opts.IncludeIntegrationEventHandlersFrom(typeof(ReserveStockWhenOrderPlaced).Assembly);   // IIntegrationEventHandler<T> → Wolverine handler
opts.ListenToRabbitQueue(OrderingEventsQueue, q => q.BindExchange(OrderingTopology.EventsExchange))
    .ListenerCount(1)        // một message một lúc: hai reservation cùng SKU song song chỉ đánh nhau về version
    .PreFetchCount(10);
```

Handler **không đổi một dòng**: vẫn là `IIntegrationEventHandler<OrderPlacedIntegrationEvent>` với `HandleAsync(event, ct)`.
`IncludeIntegrationEventHandlersFrom` quét assembly, gọi `opts.Discovery.IncludeType(t)` cho từng class. Wolverine sinh code: tạo
scope, resolve dependency, gọi `HandleAsync`. Application không tham chiếu Wolverine (test kiến trúc mới
`Only_infrastructure_knows_the_message_broker` canh điều này).

Inbox nghiệp vụ `IInventoryInbox` **giữ nguyên**. Vì sao vẫn cần khi Wolverine đã có durable inbox?
- Handler của ta **không** phụ thuộc trực tiếp vào `DbContext`, nên transactional middleware của Wolverine không bọc nó. Handler commit
  xong, Wolverine mới đánh dấu envelope "đã xử lý": chết giữa hai bước là giao lại.
- Inbox Wolverine nhận diện theo **envelope id**. Replay từ dead-letter, hay publish lại cùng event, là envelope mới, cùng `EventId`.

### Bước 5: Bootstrapper ghép lại

```csharp
var messaging = new MessagingSettings(connectionString, builder.Configuration.GetConnectionString("RabbitMq"));
builder.UseWolverine(opts => opts
    .UseShopFlowMessaging(messaging)
    .PublishOrderingEvents(messaging)
    .ConsumeOrderingEvents(messaging));
```

`docker-compose.yml` thêm service `rabbitmq` (`rabbitmq:4-management-alpine`, port 5672 và UI 15672, user demo `shopflow`).
`appsettings.Development.json` thêm `ConnectionStrings:RabbitMq`.

### Bước 6: Versioning message contract

Trên dây, RabbitMQ chở **JSON** và header tên kiểu: mặc định là **tên đầy đủ của .NET type**
(`ShopFlow.Ordering.Contracts.OrderPlacedIntegrationEvent`). `IntegrationEventContractTests` ghim lại:

| Thay đổi ở Ordering | Inventory bản cũ | Kết luận |
|---|---|---|
| Thêm field `currency` | Bỏ qua field lạ (tolerant reader) | ✅ an toàn |
| Xoá/đổi tên field `items` | **Không lỗi**, `Items` thành `null` | ❌ hỏng im lặng — không bao giờ làm |
| Đổi namespace/tên record | Không tìm thấy handler cho tên kiểu mới | ❌ breaking — publish kiểu mới song song |

Thay đổi breaking thì publish **kiểu mới** (ví dụ `OrderPlacedIntegrationEventV2`) song song kiểu cũ tới khi mọi consumer chuyển xong.

### Bước 7: Test với Wolverine

- **Test nhanh** (`ModularMonolith`): host Wolverine thật, module in-memory, local queue. `TrackActivity().ExecuteAndWaitAsync(...)`
  chờ tới khi **mọi** message phát sinh (kể cả retry, dead-letter) xử lý xong. Không `sleep`, không poll.
  `session.Sent`, `session.Executed`, `session.MovedToErrorQueue` để assert.
- **Postgres** (`WolverineOutboxTests`): outbox thật trong schema `wolverine`; commit lỗi thì không message nào được gửi.
- **End-to-end** (`PostgresApiTests`): Testcontainers PostgreSQL **và RabbitMQ**; assert envelope đi qua
  `rabbitmq://queue/inventory.ordering-events`.
- Inventory test riêng: `IntegrationEventDelivery.DeliverAsync` (TestKit) gọi handler y như Wolverine (scope mới, instance mới) mà
  không cần host.

### `start/`: bạn làm gì

5 chỗ `// TODO Lab 29`:

| File | Việc |
|---|---|
| `EfUnitOfWork.cs` | `Enroll` + `PublishAsync` + `SaveChangesAndFlushMessagesAsync(AllowMultiples)` |
| `InMemoryUnitOfWork.cs` | Map event, ghi log, publish qua `IMessageBus` nếu có |
| `OrderingMessaging.cs` | `PublishMessage<T>().ToRabbitExchange(...)` cho 2 event |
| `InventoryMessaging.cs` | Include handler + `ListenToRabbitQueue(...).BindExchange(...)` |
| `ShopFlowMessaging.cs` | Hai retry policy |

`start/` build được; **7 test nhanh đỏ** (10 khi có Docker). Làm xong cả 5 chỗ thì tất cả xanh.

## ⚖️ So sánh phương án

### Outbox tự viết (Lab 28) hay outbox của Wolverine?

| Tiêu chí | Tự viết (Lab 28) | Wolverine durable outbox |
|---|---|---|
| Dòng code phải bảo trì | ~250 dòng + test | ~40 dòng cấu hình |
| Độ trễ | Chu kỳ poll (2 s) | Gửi ngay sau commit; agent nền chỉ để **phục hồi** |
| Retry | Đếm số lần, không cooldown | Policy theo loại exception, cooldown, schedule, requeue |
| Message lỗi mãi | Nằm trong bảng, chặn message sau | Dead-letter queue (RabbitMQ) / `wolverine_dead_letters` |
| Hiểu sâu, debug | Toàn bộ code trước mặt | Phải đọc docs; code sinh lúc chạy |
| Phụ thuộc | Không | Wolverine + JasperFx + Weasel; ràng buộc version (Bước 1) |
| Chuyển broker | Viết lại relay | Đổi transport (Azure Service Bus, Kafka…) |

**Chọn:** Wolverine cho ShopFlow vì có broker, nhiều team sắp subscribe, cần dead-letter. Tự viết hợp lý khi chỉ có một module nghe,
không broker, hoặc team không được thêm dependency. **Lab 28 không phí**: hiểu outbox tự viết là cách duy nhất để biết Wolverine làm
gì khi nó hỏng.

### Wolverine, MassTransit hay NServiceBus?

| | Wolverine | MassTransit | NServiceBus |
|---|---|---|---|
| License | MIT | v9 thương mại (v8 Apache 2.0) | Thương mại |
| Outbox EF Core | Có | Có | Có |
| Mô hình handler | Method convention, sinh code | `IConsumer<T>` | `IHandleMessages<T>` |

Quy ước repo: không dùng thư viện cần license key → Wolverine.

### RabbitMQ: fanout, direct hay topic?

| Exchange | Route theo | Dùng khi |
|---|---|---|
| fanout | Không gì cả, gửi tất cả queue bind | Mọi subscriber muốn mọi event của Ordering (ta chọn) |
| direct | Routing key khớp chính xác | Subscriber chỉ muốn đúng một loại |
| topic | Mẫu `ordering.order.*` | Nhiều loại event, subscriber lọc theo mẫu |

Fanout đơn giản nhất. Khi Ordering có nhiều loại event mà Shipping chỉ cần một phần, chuyển sang topic để broker lọc giúp, thay vì
consumer nhận rồi bỏ.

### Retry: thử ngay, cooldown, hay schedule?

| Cách | Tốt cho | Rủi ro |
|---|---|---|
| `RetryNow` / `RetryTimes` | Xung đột version (dữ liệu mới đã có) | Lỗi hạ tầng: thử lại ngay vẫn lỗi |
| `RetryWithCooldown` | Lỗi chập chờn vài trăm ms | Giữ listener bận trong lúc chờ |
| `ScheduleRetry` | Hạ tầng sập vài phút | Cần durable storage; thứ tự thay đổi |
| `MoveToErrorQueue` ngay | Lỗi vĩnh viễn (dữ liệu sai) | — |

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên bản copy của `solution/`.

**Kịch bản 1: consumer không idempotent + redelivery.** Xoá dòng `TryStartAsync` ở đầu `ReserveStockWhenOrderPlaced`:

```
total: 582, failed: 4
MessagingTests.OrderPlaced_delivered_again_after_the_cancellation_does_not_reserve_the_stock_again
  (await shop.StockAsync("IP16-128")).Reserved should be 0 but was 3
MessagingTests.The_same_event_delivered_twice_reserves_the_stock_once
  shop.Services.GetRequiredService<InMemoryInbox>().Count should be 1 but was 0
WolverineOutboxTests.Inventory_handles_an_event_delivered_twice_only_once
WolverineOutboxTests.The_order_is_committed_with_its_message_which_Inventory_then_handles
```

Đơn đã huỷ, `OrderPlaced` được gửi lại (envelope mới) → Inventory giữ 3 chiếc iPhone cho một đơn không còn ai mua. Đúng ticket SF-2905.
Inbox của Wolverine không cứu vì envelope id khác. **Fix:** giữ inbox nghiệp vụ theo `EventId`.

**Kịch bản 2: "gửi trước cho nhanh".** Trong `EfUnitOfWork`, thay `SaveChangesAndFlushMessagesAsync` bằng:

```csharp
await outbox.FlushOutgoingMessagesAsync();   // gửi TRƯỚC
await db.SaveChangesAsync(ct);
```

```
total: 582, failed: 5
WolverineOutboxTests.When_the_commit_fails_no_message_is_ever_sent
  messages.Sent.MessagesOf<OrderPlacedIntegrationEvent>() should be empty but had 1 item
PostgresApiTests.An_order_lives_its_whole_life_over_HTTP_and_PostgreSQL
  Response status code does not indicate success: 404 (Not Found).
(+ 3 PostgresApiTests khác cùng 404)
```

Hai hậu quả: commit lỗi nhưng message đã đi (**ghost event**), và đơn hợp lệ cũng không còn trong database (404 khi đọc lại) vì thứ tự
transaction mà outbox đã enroll bị phá. **Fix:** chỉ một lệnh `SaveChangesAndFlushMessagesAsync`: commit rồi mới gửi.

**Kịch bản 3: bỏ retry policy.** Xoá hai dòng `opts.Policies.OnException…` trong `ShopFlowMessaging`:

```
total: 582, failed: 2
MessagingTests.A_transient_failure_is_retried_and_the_stock_is_reserved
  …Count(r => r.Message is OrderPlacedIntegrationEvent) should be 2 but was 1
MessagingTests.A_message_that_keeps_failing_goes_to_the_dead_letter_queue_instead_of_retrying_forever
  … should be 4 but was 1
```

Không có policy, Wolverine chuyển message vào dead-letter queue sau **một** lần lỗi. Một xung đột version vô hại (hai đơn cùng giữ SKU
cuối) thành một message chết, kho không giữ hàng. **Fix:** retry cho lỗi tạm thời, dead-letter chỉ khi hết lượt.

## 🔭 Quan sát

```powershell
docker compose up -d postgres rabbitmq
```

```powershell
dotnet run --project labs/29-messaging-rabbitmq/solution/src/ShopFlow.Bootstrapper
```

1. Mở `http://localhost:15672` (shopflow / shopflow_dev). Tab **Exchanges**: `ordering.events` (fanout). Tab **Queues**:
   `inventory.ordering-events`, `wolverine-dead-letter-queue`. Vào exchange xem **Bindings**.
2. Chạy phần "Lab 29" trong `ShopFlow.Bootstrapper.http`: đặt 2 `CASE-01`, rồi `GET /inventory/CASE-01`. `reserved` tăng gần như
   ngay (không còn chờ chu kỳ 2 s).
3. Trong PostgreSQL:
   ```sql
   SELECT table_name FROM information_schema.tables WHERE table_schema = 'wolverine';
   SELECT * FROM inventory."InboxMessages" ORDER BY "ProcessedAt" DESC LIMIT 5;
   ```
4. Tắt Inventory? Không làm được trong modular monolith, nhưng có thể **dừng RabbitMQ** (`docker stop shopflow-rabbitmq`), đặt đơn
   (vẫn 201), xem `wolverine.wolverine_outgoing_envelopes` có dòng chờ, rồi `docker start shopflow-rabbitmq`: Wolverine gửi lại.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/29-messaging-rabbitmq/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/29-messaging-rabbitmq/solution/ShopFlow.slnx
```

- Không Docker: **541/541** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **582/582** xanh.
- `start/`: build xanh, 7 test nhanh đỏ (10 khi chạy đủ).

## 🎤 Góc phỏng vấn

**1. Đã có message broker, sao còn cần outbox?**
Gửi lên broker là một lần ghi ngoài database. Commit rồi gửi: chết giữa chừng thì mất message. Gửi rồi commit: commit lỗi thì có ghost
event. Outbox lưu message trong cùng transaction với dữ liệu, gửi sau commit, gửi lại tới khi broker nhận.

**2. Wolverine có durable inbox, sao còn tự giữ inbox `EventId`?**
Inbox Wolverine nhận diện theo envelope id, nên bắt được redelivery của **cùng** envelope. Publish lại cùng event, hay replay từ
dead-letter, tạo envelope mới. Ngoài ra handler không dùng `DbContext` trực tiếp thì việc đánh dấu envelope không nằm trong transaction
của handler. Idempotency phải ở **nghiệp vụ**.

**3. Exactly-once delivery có tồn tại không?**
Giữa hai hệ thống qua mạng thì không có exactly-once **delivery**. Có at-least-once delivery + consumer idempotent = **exactly-once
processing** (về hiệu ứng).

**4. Retry vô hạn có gì sai?**
Poison message chặn queue (hoặc tốn tài nguyên mãi) và che giấu lỗi. Retry có giới hạn, có cooldown, theo loại lỗi; hết lượt thì
dead-letter để người xem.

**5. Dead-letter queue đầy thì làm gì?**
Là tín hiệu cảnh báo (alert theo độ dài queue). Xem lỗi, sửa nguyên nhân (code hoặc dữ liệu), rồi replay. Replay an toàn vì consumer
idempotent.

**6. Fanout, direct, topic khác nhau ra sao?**
Fanout copy cho mọi queue bind, không xem routing key. Direct so routing key chính xác. Topic so theo mẫu có `*` và `#`.

**7. Làm sao đổi một integration event mà không làm vỡ consumer?**
Chỉ thêm field tuỳ chọn (consumer cũ bỏ qua). Không đổi tên/xoá field, không đổi tên/namespace type. Thay đổi breaking: publish kiểu
mới song song, cho consumer chuyển dần, rồi mới bỏ kiểu cũ.

**8. Sao không để message handler tự gọi thẳng repository của module khác cho nhanh?**
Mất ranh giới module (Lab 27). Handler thuộc module nhận, chỉ biết contract của module gửi.

**9. Ack tự động (auto-ack) của RabbitMQ nguy hiểm thế nào?**
Broker coi message đã giao khi gửi đi. Consumer chết giữa chừng là mất message. Ack thủ công sau khi xử lý xong thì an toàn, đổi lại
phải chịu redelivery.

**10. Test code bất đồng bộ qua broker thế nào cho ổn định?**
Không `Thread.Sleep`. Dùng công cụ biết khi nào hệ thống "yên": tracked session của Wolverine (chờ mọi message phát sinh xử lý xong),
hoặc poll có timeout. Test nhanh dùng local queue; test đầu-cuối dùng broker thật trong container.

## 📚 Đọc thêm

- ⭐ [Durable Messaging — Wolverine](https://wolverinefx.net/guide/durability/) — vì sao không 2PC; ba kiểu lỗi khi không có outbox;
  DurabilityAgent phục hồi envelope sau khi node chết; outbox vẫn là at-least-once.
- ⭐ [Transactional Inbox and Outbox with EF Core — Wolverine](https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html)
  — `MapWolverineEnvelopeStorage`, `IDbContextOutbox`, `Enroll`, `SaveChangesAndFlushMessagesAsync`, `MultiFlushMode`.
- ⭐ [AMQP 0-9-1 Model Explained — RabbitMQ](https://www.rabbitmq.com/tutorials/amqp-concepts) — exchange, queue, binding, bốn loại
  exchange, ack thủ công và redelivery.
- [Using Rabbit MQ — Wolverine](https://wolverinefx.net/guide/messaging/transports/rabbitmq/) — kết nối, `AutoProvision`, cluster,
  hàng đợi reply.
- [Error Handling — Wolverine](https://wolverinefx.net/guide/handlers/error-handling.html) — retry, cooldown, requeue, schedule, discard,
  error queue, pause listener, jitter.
- [Test Automation Support — Wolverine](https://wolverinefx.net/guide/testing.html) — tracked session, timeout, chờ dead-letter.
- [Consumer Acknowledgements and Publisher Confirms — RabbitMQ](https://www.rabbitmq.com/docs/confirms) — auto-ack vs manual ack,
  prefetch, publisher confirms.
- [Dead Letter Exchanges — RabbitMQ](https://www.rabbitmq.com/docs/dlx) — khi nào message bị dead-letter, header `x-death`.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `NU1605` downgrade `Microsoft.Extensions.*` khi restore | Wolverine 7.x → Npgsql 11 trên repo .NET 10 / Npgsql 10 | Dùng WolverineFx 6.68.x (Bước 1) |
| `InvalidServiceLocationException` khi handler chạy lần đầu | Wolverine 6 cấm service location; adapter `internal` / đăng ký lambda | `opts.ServiceLocationPolicy = AlwaysAllowed` hoặc đăng ký kiểu public |
| `CheckoutCartHandler` bị coi là message handler | Conventional discovery theo hậu tố `Handler` | `DisableConventionalDiscovery()` + include tường minh |
| Message vào dead-letter sau 1 lần lỗi | Không có retry policy | `OnException<…>().RetryWithCooldown(…)` (💥 3) |
| Kho giữ hàng cho đơn đã huỷ sau khi replay | Tin vào inbox Wolverine, bỏ inbox nghiệp vụ | Inbox `(EventId, Handler)` (💥 1) |
| Ghost event / đơn biến mất | Flush outbox trước commit | `SaveChangesAndFlushMessagesAsync` (💥 2) |
| Lần flush thứ hai không gửi gì | `MultiFlushMode.OnlyOnce` mặc định | `AllowMultiples` khi unit of work có thể lồng |
| Test chờ `TrackActivity` bị timeout lần đầu | Sinh code + compile Roslyn mất vài giây; timeout mặc định 5 s | `TrackActivity(TimeSpan.FromSeconds(30))` |
| Host không khởi động, lỗi kết nối 5672 | RabbitMQ chưa chạy | `docker compose up -d rabbitmq` |
| Consumer cũ nhận `Items = null` | Ordering đổi tên/xoá field | Chỉ thêm field; breaking thì kiểu mới song song |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
