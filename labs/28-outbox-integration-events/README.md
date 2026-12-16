# Lab 28 — Outbox & Integration Events: "Đơn đã lưu nhưng Kho không nhận được event"

> Module 4 · ~4 giờ · Yêu cầu: Lab 27 · Jira: `TECH-204`

## 🎫 Ticket

> **SF-2804** · Người báo: **Hùng (Trưởng kho)** · Ưu tiên: **Critical**
>
> "Tối thứ Sáu, lúc 21:03, có **7 đơn** đặt **AirPods Pro 2** (`APP-PRO2`) đã lưu, khách đã nhận e-mail xác nhận, nhưng kho **không giữ
> hàng** cho đơn nào. Hệ thống tồn báo còn đủ nên lại bán tiếp. Sáng thứ Hai, kho đếm thiếu 14 chiếc."
>
> Bình luận của Tú (dev Ordering): "Em xem log rồi. Đúng 21:03 là lúc deploy bản mới, pod cũ bị kill. Còn có 2 dòng
> `Integration event OrderPlacedIntegrationEvent was NOT handled … it is lost` vì database Kho bị timeout. Lab 27 đã nói trước là
> event sẽ mất mà."
>
> Bình luận của chị Minh (Tech Lead): "Nói trước không có nghĩa là chấp nhận được. Yêu cầu:
> 1. Đơn **đã lưu** thì Kho **chắc chắn** nhận được event, dù process chết hay Kho đang lỗi. Sớm hay muộn thôi.
> 2. Đơn **không lưu được** thì Kho **không bao giờ** nghe nói tới nó.
> 3. Kho nhận **trùng** event thì vẫn chỉ xử lý **một lần**."

**Bạn sẽ học:**
- **Domain event** và **integration event** khác nhau thế nào, và ai dịch cái này sang cái kia.
- **Dual-write problem**: ghi vào hai chỗ (database và bus) mà không có transaction chung.
- **Transactional Outbox**: ghi event vào bảng outbox **trong cùng transaction** với aggregate.
- **Relay** (background publisher), **at-least-once delivery**, thứ tự event, giới hạn số lần thử.
- **Inbox / Idempotent Consumer**: nhận trùng vẫn chỉ xử lý một lần.

## 🔍 Vì sao vấn đề này xảy ra

### Lab 27: hai lần ghi, không có transaction chung

Luồng của Lab 27:

```
CheckoutCart → EfUnitOfWork.SaveChanges (COMMIT đơn)
             → dispatch domain event OrderPlaced
             → PublishOrderPlaced (handler) → bus.PublishAsync(OrderPlacedIntegrationEvent)
             → ReserveStockWhenOrderPlaced (Inventory, transaction riêng)
```

Use case ghi vào **hai chỗ**: bảng `ordering."Orders"` và bus. Hai chỗ này không có transaction chung. Đó là **dual-write
problem**. Mọi thứ trông ổn cho tới khi có gì đó hỏng **giữa** hai lần ghi:

| Thứ tự | Chuyện có thể xảy ra | Hậu quả |
|---|---|---|
| Commit **rồi** publish (Lab 27) | Process chết sau commit, trước publish (deploy, OOM, mất điện) | Đơn có, event **mất** |
| Commit rồi publish (Lab 27) | Subscriber lỗi (DB Kho timeout), bus nuốt exception | Event **mất**, chỉ còn một dòng log |
| Publish **rồi** commit | Commit lỗi (trùng e-mail, xung đột version, DB rớt) | Kho giữ hàng cho một đơn **không tồn tại**: event **ma** (ghost event) |
| Retry để khỏi mất | Publish thành công nhưng chưa kịp ghi "đã gửi" thì chết | Kho nhận **hai lần** |

Ticket SF-2804 là dòng 1 và dòng 2. 💥 1 tái hiện dòng 3, 💥 2 tái hiện dòng 1–2, 💥 3 tái hiện dòng 4.

### Vì sao không dùng distributed transaction (2PC)?

Có thể bọc database và broker trong một **two-phase commit**. Trang *Transactional outbox* của Chris Richardson loại phương án này
ngay ở phần "forces": nhiều database và broker không hỗ trợ 2PC, và ràng ứng dụng vào cả hai là điều không mong muốn. Kamil Grzybek
nêu thêm giới hạn về độ trễ, thông lượng, khả năng scale và availability. Tài liệu .NET Microservices của Microsoft cũng khuyên tránh
MSDTC giữa các service.

### Ý tưởng: biến hai lần ghi thành một

Nếu bus không cùng transaction với database được, thì **đưa event vào database**. "Đơn đã đặt" và "cần báo Kho rằng đơn đã đặt" trở
thành **một** lần commit: có cả hai hoặc không có gì. Một tiến trình khác đọc bảng đó và gửi đi sau, gửi lại bao nhiêu lần cũng được
cho tới khi thành công. Đây là **Transactional Outbox**.

Gửi lại thì có thể trùng. Vì thế phía nhận phải **idempotent**: ghi nhớ event nào đã xử lý (**Inbox**).

## 🛠️ Giải quyết

### Bước 1: Domain event ở trong, integration event ra ngoài

| | Domain event (`OrderPlaced`) | Integration event (`OrderPlacedIntegrationEvent`) |
|---|---|---|
| Nằm ở | `Ordering.Domain` | `Ordering.Contracts` (công khai) |
| Kiểu dữ liệu | `OrderId`, `Money`, `OrderLine` | `Guid`, `string`, `int`: nguyên thuỷ, serialize được |
| Ai nghe | Handler **trong** Ordering (e-mail, dọn giỏ) | **Module khác** (Inventory) |
| Đổi được không | Thoải mái | Là API: thêm field được, đổi hoặc xoá thì phải versioning |
| Gửi lúc nào | Sau commit, cùng process | Ghi vào outbox **trước** commit, relay gửi sau |

Lab 27 dịch domain event sang integration event trong handler `PublishOrderPlaced`, **sau** commit, bằng cách đọc lại đơn từ
repository. Lab 28 dịch **trước** commit, nên không đọc lại được (đơn chưa có trong DB). Vì vậy domain event phải tự mang đủ dữ liệu:
`OrderPlaced` và `OrderCancelled` có thêm `Lines` (value object `OrderLine`, không phải aggregate, nên
`DomainEventConventionTests` vẫn xanh).

Việc dịch nằm ở một chỗ, [`OrderingIntegrationEvents`](solution/src/Modules/Ordering/ShopFlow.Ordering.Application/Orders/OrderingIntegrationEvents.cs):

```csharp
public sealed class OrderingIntegrationEvents(TimeProvider? clock = null) : IntegrationEventMapper(clock)
{
    protected override object? Map(IDomainEvent domainEvent, DateTimeOffset now) => domainEvent switch
    {
        OrderPlaced placed => new OrderPlacedIntegrationEvent(
            Guid.CreateVersion7(now), placed.OrderId.Value, placed.CustomerId.Value, Items(placed.Lines), now),
        OrderCancelled cancelled => new OrderCancelledIntegrationEvent(
            Guid.CreateVersion7(now), cancelled.OrderId.Value, Items(cancelled.Lines), now),
        _ => null,   // OrderPaid, OrderShipped…: không module nào khác cần
    };
}
```

Hai handler `PublishOrderPlaced`/`PublishOrderCancelled` của Lab 27 bị xoá. `OrderPlaced` giờ chỉ còn 2 domain-event handler.

### Bước 2: Bảng outbox

[`OutboxMessage`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/Outbox.cs) nằm trong BuildingBlocks; mỗi module có
**bảng riêng trong schema của mình** (`ordering."OutboxMessages"`, migration `AddOutbox`):

| Cột | Ý nghĩa |
|---|---|
| `Id` (uuid) | Khoá chính |
| `Sequence` (bigint identity) | Thứ tự chèn, cũng là **thứ tự gửi** (xem 🔭) |
| `Type` | `"ShopFlow.Ordering.Contracts.OrderPlacedIntegrationEvent, ShopFlow.Ordering.Contracts"`, đủ để deserialize, không gắn version assembly |
| `Content` (jsonb) | Integration event dạng JSON. Là **contract công khai**, không phải domain event |
| `OccurredAt` | Lúc ghi |
| `ProcessedAt` (null) | `null` = chưa gửi |
| `Attempts`, `LastError` | Số lần gửi lỗi, lỗi gần nhất |

Relay hỏi "còn gì chưa gửi?" vài giây một lần. Index **partial** `IX_OutboxMessages_Pending … WHERE "ProcessedAt" IS NULL` chỉ chứa
vài dòng đang chờ, dù bảng đã có hàng triệu dòng đã gửi.

### Bước 3: Unit of work ghi outbox trong cùng transaction

[`EfUnitOfWork`](solution/src/Modules/Ordering/ShopFlow.Ordering.Infrastructure/Persistence/EfCore/EfUnitOfWork.cs):

```csharp
var raised = db.ChangeTracker.Entries<IHasDomainEvents>()
    .SelectMany(entry => entry.Entity.PullDomainEvents())
    .ToList();                                                       // 1. lấy event TRƯỚC khi save

db.OutboxMessages.AddRange(integrationEvents.ToOutboxMessages(raised));   // 2. thêm vào CÙNG DbContext

await db.SaveChangesAsync(ct);                                       // 3. MỘT transaction: đơn + outbox
await events.DispatchAsync(raised, ct);                              // 4. domain event trong module, như Lab 16
```

Không có dòng nào publish ra bus. Commit lỗi thì đơn và dòng outbox cùng rollback, nên không có event ma (💥 1).
`InMemoryUnitOfWork` làm y hệt với `InMemoryOrderingOutbox` (một `List`).

### Bước 4: Relay: đọc outbox và gửi đi

[`OutboxProcessor<TStore>`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/Outbox.cs) xử lý một lượt:

```csharp
foreach (var message in await store.GetPendingAsync(options.BatchSize, options.MaxAttempts, ct))
{
    try
    {
        await bus.PublishAsync(message.ToIntegrationEvent(), ct);
        message.MarkProcessed(clock.GetUtcNow());
    }
    catch (Exception error) when (error is not OperationCanceledException)
    {
        message.MarkFailed(error);                   // Attempts++, LastError
        await store.SaveChangesAsync(ct);
        break;                                       // DỪNG lượt này: giữ thứ tự event
    }
    await store.SaveChangesAsync(ct);                // lưu sau TỪNG message
}
```

- **At-least-once:** process chết sau `PublishAsync` nhưng trước `SaveChangesAsync` thì lượt sau gửi lại. Không bao giờ mất, nhưng có
  thể trùng. Lưu sau từng message để mỗi lần chết chỉ gửi trùng tối đa một message.
- **Dừng lượt khi lỗi:** nếu bỏ qua `OrderPlaced` lỗi rồi gửi tiếp `OrderCancelled` của cùng đơn, Kho sẽ nhận "huỷ" trước "đặt".
  Cái giá: một message hỏng chặn các message sau nó trong tối đa `MaxAttempts` lượt.
- **Giới hạn số lần thử** (`MaxAttempts = 5`): message hỏng mãi (ví dụ không deserialize được) không bị thử vô hạn. Nó **không bị
  xoá**: nằm lại với `LastError` để người vận hành xem. Đây là phiên bản tối giản của dead-letter queue (Lab 29).

[`OutboxBackgroundService<TStore>`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/OutboxBackgroundService.cs) gọi
processor mỗi `PollingInterval` (mặc định 2 s; cấu hình `Outbox:PollingIntervalMs`; API test dùng 50 ms) bằng `PeriodicTimer`, mỗi
lượt một DI scope mới. Lỗi DB thì log rồi thử lại ở tick sau. Module đăng ký relay bằng `services.AddOutboxRelay<IOrderingOutbox>()`.
Mỗi module có interface outbox riêng nên outbox của hai module không đụng nhau trong DI.

### Bước 5: Bus không nuốt lỗi nữa

Lab 27: subscriber lỗi thì bus log và **nuốt** exception. Lab 28:
[`InProcessIntegrationEventBus`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/IntegrationEvents.cs) vẫn cho **mọi**
subscriber chạy (mỗi cái một scope), nhưng cuối cùng ném `IntegrationEventDeliveryException` nếu có cái nào lỗi. Relay bắt lỗi đó,
giữ message lại và gửi lại **cho tất cả** subscriber ở lượt sau. Subscriber đã xử lý xong lần trước sẽ bỏ qua nhờ inbox.

`PublishAsync` giờ nhận `object`: relay chỉ biết event qua JSON và `Type`, không biết kiểu lúc compile.

### Bước 6: Inbox: Inventory xử lý mỗi event một lần

`StockItem.Reserve` đã idempotent **theo đơn** từ Lab 27. Vậy cần inbox để làm gì? Thử chuỗi sau:

1. `OrderPlaced` → reserve 3.
2. `OrderCancelled` → release.
3. Relay gửi **lại** `OrderPlaced` (chết trước khi đánh dấu đã gửi) → `Reserve` thấy chưa có reservation → **reserve 3 cho một đơn đã
   huỷ**.

Idempotent theo từng thao tác chưa đủ; cần nhớ **event nào đã xử lý**.
[`InboxMessage`](solution/src/BuildingBlocks/ShopFlow.BuildingBlocks.Application/Inbox.cs) có khoá `(EventId, Handler)`, bảng
`inventory."InboxMessages"` (migration `AddInbox`). Handler bắt đầu bằng:

```csharp
if (!await inbox.TryStartAsync(placed.EventId, nameof(ReserveStockWhenOrderPlaced), ct))
    return;   // đã xử lý rồi: bỏ qua
```

`EfInventoryInbox.TryStartAsync` chỉ **thêm** dòng vào `InventoryDbContext`. `IInventoryUnitOfWork` commit nó **cùng transaction**
với việc giữ hàng. Handler lỗi thì không có gì được ghi, nên lượt sau xử lý lại. Hai lần giao song song cùng qua được bước kiểm tra
thì lần commit thứ hai vi phạm khoá chính, rollback, và lượt retry sau tìm thấy dòng inbox. Kết quả vẫn là xử lý đúng một lần.

Khoá có `Handler` vì một module có thể có nhiều handler cho cùng một event, mỗi handler xử lý event đó một lần. Trang *Idempotent
Consumer* dùng đúng khoá `(subscriberId, messageID)`.

Inbox in-memory (`InMemoryInventoryInbox`, scoped) giữ danh sách "đã bắt đầu" và chỉ ghi vào kho chung khi UoW commit, để hành vi
giống bản EF.

### Bước 7: Test với eventual consistency

- Test in-memory gọi relay **tường minh** (`RelayOutbox(services)`) thay vì chờ background service. Test xác định, không cần `Delay`.
- Test API dùng `Eventually.Until(probe, done)`: poll 50 ms cho tới khi thấy trạng thái mong đợi hoặc hết 10 s. Không dùng
  `Task.Delay` cố định, vì nó hoặc quá ngắn (flaky) hoặc phí thời gian.
- `OutboxPersistenceTests` (Postgres thật): đơn và dòng outbox commit cùng nhau; commit lỗi thì không có dòng outbox và spy không
  nhận gì; gửi trùng thì inbox chỉ có một dòng.

### `start/`: bạn làm gì

`start/` đã có bảng, migration, `OutboxMessage`, mapper, store, background service, inbox adapter và test. Có 5 chỗ
`// TODO Lab 28` (đang no-op, app vẫn chạy):

| File | Việc |
|---|---|
| `Ordering.Infrastructure/Persistence/EfCore/EfUnitOfWork.cs` | Ghi integration event vào `db.OutboxMessages` **trước** `SaveChangesAsync` |
| `Ordering.Infrastructure/Persistence/InMemoryUnitOfWork.cs` | Như trên, với outbox in-memory |
| `BuildingBlocks.Application/Outbox.cs` | `OutboxProcessor.ProcessPendingAsync`: relay, lỗi thì `MarkFailed` và dừng lượt |
| `Inventory.Application/OrderingEventHandlers.cs` (×2) | Kiểm tra inbox ở đầu handler |

9 test nhanh đang đỏ (`OutboxTests`, `ModuleCommunicationTests`, một test API), thêm 3 test Postgres khi chạy cả integration.

## ⚖️ So sánh phương án

### Làm sao để "đã lưu thì chắc chắn được gửi"?

| | Publish trước commit | Commit rồi publish (Lab 27) | 2PC / MSDTC | **Transactional Outbox** ✅ | Transaction log tailing (CDC) | Event Sourcing |
|---|---|---|---|---|---|---|
| Event ma khi commit lỗi | **Có** (💥 1) | Không | Không | Không | Không | Không |
| Mất event khi chết giữa chừng | Không | **Có** (💥 2) | Không | Không | Không | Không |
| Gửi trùng | Có thể | Không (nhưng mất) | Không | **Có** → cần inbox | Có | Có |
| Hạ tầng thêm | Không | Không | Coordinator, driver hỗ trợ XA | Một bảng + relay | Debezium / logical replication | Event store (Marten, Lab 32) |
| Độ trễ | Tức thì | Tức thì | Tức thì | Tối đa một polling interval | Gần tức thì | Gần tức thì |
| Ghi chú | Sai | Lab 27 chấp nhận để đơn giản | Hầu như không dùng giữa DB và broker | Phổ biến nhất, dễ hiểu | Không tốn query poll, nhưng gắn với log của RDBMS | Microsoft gọi là một trong những cách tốt nhất, nhưng đổi cả mô hình lưu trữ |

### Relay chạy bằng gì?

| | **`BackgroundService` + `PeriodicTimer`** ✅ | Quartz.NET job (Grzybek, Milan) | Logical replication / WAL | Wolverine durable outbox (Lab 29) |
|---|---|---|---|---|
| Phụ thuộc | Không (có sẵn trong .NET) | Quartz | Debezium hoặc code đọc WAL | Wolverine |
| Chạy chồng lượt | Không (một vòng lặp) | Cần `[DisallowConcurrentExecution]` | Không | Framework lo |
| Nhiều instance | Gửi trùng (inbox chịu được) → cần `FOR UPDATE SKIP LOCKED` hoặc leader | Tương tự | Một reader | Framework lo |
| Dùng khi | Học, hệ thống nhỏ vừa | Đã có Quartz | Thông lượng rất lớn | Production với broker |

### Phía nhận chống trùng bằng gì?

| | Idempotent tự nhiên | **Bảng inbox** ✅ | Message ID lưu trong entity |
|---|---|---|---|
| Ví dụ | "đặt giá = 25", `Reserve` theo đơn | `inventory."InboxMessages"` `(EventId, Handler)` | `StockItem` nhớ các event ID đã áp dụng |
| Ưu | Không cần lưu gì | Tổng quát, một cơ chế cho mọi handler | Không cần bảng riêng, nằm sẵn trong transaction của entity |
| Nhược | Không phải thao tác nào cũng làm được ("cộng 5", trừ tiền); không chặn được event cũ đến sau (💥 3) | Thêm một bảng, thêm một query | Làm phình entity |

Nên dùng **cả hai**: thao tác idempotent tự nhiên khi có thể, và inbox để chặn những gì còn lại.

### Dừng lượt hay bỏ qua message lỗi?

| | **Dừng lượt** ✅ | Bỏ qua, gửi tiếp |
|---|---|---|
| Thứ tự | Giữ | Có thể đảo (huỷ trước đặt) |
| Một message hỏng | Chặn các message sau nó tối đa `MaxAttempts` lượt | Không chặn ai |
| Hợp khi | Event của cùng aggregate phụ thuộc thứ tự | Event độc lập; hoặc phân vùng theo aggregate (broker partition key) |

## 💥 Break & Fix

Cả ba kịch bản đã chạy thật trên một bản copy của `solution/`.

**Kịch bản 1: publish trước khi commit (event ma).** Trong `EfUnitOfWork`, thêm tham số `IIntegrationEventBus? bus = null` và thay dòng
ghi outbox bằng:

```csharp
foreach (var message in integrationEvents.ToOutboxMessages(raised))
    await bus!.PublishAsync(message.ToIntegrationEvent(), ct);   // gửi TRƯỚC SaveChangesAsync
```

```
OutboxPersistenceTests.When_the_commit_fails_there_is_no_outbox_row_and_nobody_hears_of_the_order
  _spy.Received should not contain an element satisfying the condition (e.OrderId == order.Id.Value) but does
```

Khách hàng trùng e-mail làm commit lỗi, đơn không tồn tại, nhưng subscriber đã nhận `OrderPlacedIntegrationEvent`. Inventory sẽ giữ
hàng cho một đơn ma. **Fix:** chỉ ghi outbox, không publish trong unit of work.

**Kịch bản 2: quay lại Lab 27, commit rồi mới publish.** Trong `InMemoryUnitOfWork`, bỏ `outbox.Add(...)` và publish sau commit, nuốt
lỗi như Lab 27:

```csharp
await events.DispatchAsync(raised, ct);
foreach (var message in integrationEvents.ToOutboxMessages(raised))
    try { if (bus is not null) await bus.PublishAsync(message.ToIntegrationEvent(), ct); }
    catch (IntegrationEventDeliveryException) { /* log… và mất */ }
```

```
ShopFlow.Ordering.Application.Tests → total: 127, failed: 7
OutboxTests.A_failing_subscriber_keeps_the_message_pending_and_the_next_poll_retries_it
  Outbox(services) should have single item but had 0 items
```

Subscriber lỗi đúng một lần là event mất luôn. Không còn gì để retry. Process chết giữa `DispatchAsync` và `PublishAsync` cũng mất
y như vậy (đó là sự cố 21:03). **Fix:** ghi outbox trước commit.

**Kịch bản 3: bỏ inbox.** Xoá dòng `TryStartAsync` ở đầu `ReserveStockWhenOrderPlaced`:

```
total: 577, failed: 4
OutboxTests.OrderPlaced_delivered_again_after_the_cancellation_does_not_reserve_the_stock_again
  (await Stock(services, "IP16-128")).Reserved should be 0 but was 3
OutboxPersistenceTests.Inventory_handles_an_event_delivered_twice_only_once
```

`Reserve` idempotent theo đơn không cứu được: reservation đã được release, nên `OrderPlaced` gửi lại tạo reservation mới cho một đơn
**đã huỷ**. Hàng bị khoá vĩnh viễn. **Fix:** inbox.

## 🔭 Quan sát

- **Lỗi thật lúc viết lab:** `A_failed_message_holds_back_the_messages_after_it…` thỉnh thoảng đỏ. Lý do: phiên bản đầu sắp outbox
  theo `OccurredAt` rồi `Id`. Hai event của cùng một `SaveChanges` có cùng `OccurredAt` (cùng đồng hồ), và Guid v7 chỉ có thứ tự tới
  **mili giây**; phần còn lại là ngẫu nhiên. Nên `OrderCancelled` đôi khi đứng trước `OrderPlaced`. Fix: cột `Sequence` (bigint
  identity) do database cấp. Thời gian không phải là thứ tự.
- `DispatcherTests.Domain_event_handlers_are_registered_by_scanning_too` từ **3** về **2** handler cho `OrderPlaced`: e-mail và dọn
  giỏ. Việc báo module khác giờ thuộc unit of work + outbox, không còn là domain-event handler.
- Bật SQL log trong Development, gọi request Lab 28 trong `ShopFlow.Bootstrapper.http`:
  - `INSERT INTO ordering."Orders"` và `INSERT INTO ordering."OutboxMessages"` nằm trong **cùng** một batch/transaction;
  - vài giây một lần có `SELECT … FROM ordering."OutboxMessages" WHERE "ProcessedAt" IS NULL …`;
  - sau đó, ở transaction khác: `INSERT INTO inventory."InboxMessages"` cùng `UPDATE inventory."StockItems"`.
- `GET /inventory/CASE-01` ngay sau `201` có thể chưa thấy `reserved` tăng; gọi lại sau 2–3 giây thì thấy. Đó là **eventual
  consistency**: response của Ordering không chờ Inventory.
- `OutboxTests.A_message_that_keeps_failing_is_parked_after_the_maximum_attempts`: sau 5 lần, message nằm lại với `Attempts = 5`,
  `ProcessedAt = null`, `LastError = "analytics is down"`. Không lặp vô hạn, cũng không mất.

## ✅ Kiểm chứng

- [ ] `dotnet test` ở `start/` xanh toàn bộ (cả integration nếu Docker đang chạy).
- [ ] Chạy Bootstrapper với Postgres, đặt đơn, xem `ordering."OutboxMessages"`: một dòng `ProcessedAt` null, rồi có giá trị sau vài giây.
- [ ] Tắt app ngay sau khi đặt đơn (trước tick của relay), bật lại: Kho vẫn giữ hàng.
- [ ] Giải thích được vì sao outbox cho **at-least-once** chứ không phải exactly-once, và inbox bù phần còn thiếu thế nào.
- [ ] Làm lại 💥 1–3, thấy đúng test đỏ.

## 🎤 Góc phỏng vấn

<details><summary>1. Dual-write problem là gì? Cho ví dụ.</summary>

Một use case phải ghi vào **hai hệ thống** không chung transaction, ví dụ database và message broker. Lỗi giữa hai lần ghi để lại
trạng thái không nhất quán:
- commit rồi publish → chết giữa chừng → đơn có, event mất;
- publish rồi commit → commit lỗi → event ma về một đơn không tồn tại.

Không có thứ tự nào an toàn. Phải biến hai lần ghi thành một (outbox) hoặc dùng event làm nguồn sự thật (event sourcing).
</details>

<details><summary>2. Transactional Outbox hoạt động thế nào?</summary>

1. Trong **cùng transaction** với thay đổi nghiệp vụ, insert event vào bảng outbox.
2. Một **relay** (polling publisher hoặc đọc transaction log) đọc các dòng chưa gửi, publish lên broker, rồi đánh dấu đã gửi.
3. Lỗi thì giữ lại và thử ở lượt sau.

Kết quả: event được gửi **khi và chỉ khi** transaction commit, và theo thứ tự ghi. Đổi lại có thể **gửi trùng**, nên consumer phải
idempotent.
</details>

<details><summary>3. At-least-once, at-most-once, exactly-once khác nhau thế nào? Outbox cho cái nào?</summary>

- **At-most-once:** gửi một lần, không retry. Có thể mất (Lab 27).
- **At-least-once:** retry tới khi chắc chắn. Không mất, có thể trùng. Outbox cho cái này: relay chết sau khi publish, trước khi
  đánh dấu, thì gửi lại.
- **Exactly-once:** trên đường truyền gần như không đạt được. Thực tế là at-least-once + **consumer idempotent** = "xử lý đúng một
  lần" (effectively-once).
</details>

<details><summary>4. Làm consumer idempotent bằng cách nào?</summary>

- **Idempotent tự nhiên:** "đặt giá = 25" thay vì "cộng 5"; reserve theo order ID.
- **Inbox / processed-messages table:** khoá `(EventId, Handler)`, insert **trong cùng transaction** với thay đổi. Trùng thì bỏ qua,
  hoặc insert vi phạm khoá rồi rollback.
- Mỗi integration event phải có **ID ổn định** (`EventId`), sinh **một lần** lúc ghi outbox, không sinh lại lúc gửi.

Idempotent theo từng thao tác chưa đủ khi event đến **sai thứ tự hoặc đến muộn** (💥 3).
</details>

<details><summary>5. Outbox có nhược điểm gì? Scale thế nào?</summary>

- Thêm độ trễ (tối đa một polling interval) và một query mỗi tick.
- Bảng phình ra → index partial cho dòng chưa gửi, job xoá dòng cũ.
- Nhiều instance cùng poll → gửi trùng (inbox chịu được) hoặc khoá dòng bằng `SELECT … FOR UPDATE SKIP LOCKED`, hoặc chọn leader.
- Thứ tự: một message lỗi có thể chặn các message sau. Có thể phân vùng theo aggregate.
- Thông lượng rất lớn → đọc transaction log (logical replication, Debezium) thay vì poll.
- Production thường dùng framework có durable outbox/inbox (Wolverine, Lab 29; MassTransit; NServiceBus).
</details>

**Mẫu STAR:**
> **S:** 7 đơn đã lưu nhưng kho không giữ hàng: deploy giết process sau commit, và DB kho timeout làm bus nuốt event. Kho thiếu 14
> sản phẩm. **T:** Đơn đã lưu thì Kho chắc chắn biết; đơn không lưu thì Kho không biết; nhận trùng vẫn xử lý một lần. **A:** Thêm
> Transactional Outbox: unit of work ghi integration event vào `ordering."OutboxMessages"` cùng transaction với đơn; một
> `BackgroundService` relay gửi lại tới khi thành công, giữ thứ tự, dừng sau 5 lần và để lại `LastError`. Inventory có inbox
> `(EventId, Handler)` commit cùng thay đổi tồn kho. **R:** Không còn event mất hay event ma (test Postgres chứng minh commit lỗi thì
> không có dòng outbox). Gửi trùng không giữ hàng hai lần, kể cả `OrderPlaced` đến lại sau `OrderCancelled`.

## 📚 Đọc thêm

- ⭐ [Pattern: Transactional outbox — Chris Richardson (microservices.io)](https://microservices.io/patterns/data/transactional-outbox.html)
  — vì sao không 2PC; gửi khi và chỉ khi commit; relay có thể gửi trùng nên consumer phải idempotent.
- ⭐ [Pattern: Idempotent Consumer (microservices.io)](https://microservices.io/patterns/communication-style/idempotent-consumer.html)
  — bảng `PROCESSED_MESSAGES` khoá `(subscriberId, messageID)`, insert trong transaction của handler.
- ⭐ [The Outbox Pattern — Kamil Grzybek](https://www.kamilgrzybek.com/blog/posts/the-outbox-pattern) — bảng
  `OutboxMessages` (Type, Data JSON, ProcessedDate), ghi trong `UnitOfWork.CommitAsync`, Quartz job xử lý; giao "Once-Or-More".
- [Implementing the Outbox Pattern — Milan Jovanović](https://www.milanjovanovic.tech/blog/implementing-the-outbox-pattern) — bản
  PostgreSQL: `jsonb`, index partial, Quartz, `FOR UPDATE SKIP LOCKED` khi nhiều worker, logical replication.
- [Subscribing to events — .NET Microservices (Microsoft)](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)
  — bài toán atomicity khi publish, ba lựa chọn (event sourcing, transaction log mining, outbox), ví dụ thao tác idempotent.
- [Life Beyond Distributed Transactions: An Implementation Primer — Jimmy Bogard](https://www.jimmybogard.com/life-beyond-transactions-implementation-primer/)
  — dựa trên Pat Helland: lưu "ý định gửi" cùng entity, điều phối các tài nguyên không có transaction chung.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| Kho giữ hàng cho đơn không tồn tại | Publish trước commit | Chỉ ghi outbox trong UoW (💥 1) |
| Event mất khi deploy hoặc khi subscriber lỗi | Publish sau commit, nuốt lỗi | Outbox + relay retry (💥 2) |
| Hàng bị giữ cho đơn đã huỷ | Event gửi lại sau khi huỷ, không có inbox | Inbox `(EventId, Handler)` (💥 3) |
| Event tới sai thứ tự (huỷ trước đặt) | Sắp outbox theo thời gian; hoặc bỏ qua message lỗi rồi gửi tiếp | Sắp theo `Sequence`; dừng lượt khi lỗi |
| Inbox ghi "đã xử lý" nhưng tồn không đổi | Lưu inbox ở transaction riêng, trước khi xử lý | Inbox commit **cùng** UoW với thay đổi |
| `EventId` khác nhau giữa các lần gửi | Sinh `EventId` lúc publish thay vì lúc ghi outbox | Sinh một lần, lưu trong `Content` |
| Test API lúc xanh lúc đỏ | Đọc trạng thái Inventory ngay sau `201` | `Eventually.Until(...)`, hoặc chạy relay tường minh |
| `Type.GetType` trả null khi deserialize | Đổi tên/namespace class integration event | Contract là API: không đổi tên; dùng tên message ổn định (Lab 29) |
| Relay xử lý lại cả batch sau khi chết | Chỉ lưu một lần cuối batch | Lưu sau từng message |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
