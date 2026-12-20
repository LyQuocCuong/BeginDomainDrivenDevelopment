# Lab 31 — Saga / Process Manager: "Giữ hàng → trừ tiền → giao hàng; lỗi thì hoàn tác"

> Module 4 · ~4–5 giờ · Yêu cầu: Lab 21 (state machine), Lab 28–29 (outbox/inbox, Wolverine) · Docker chỉ cần cho test
> PostgreSQL/RabbitMQ · Jira: `TECH-207`

## 🎫 Ticket

> **SF-3101** · Người báo: **anh Phúc (Trưởng kho)** · Ưu tiên: **Critical**
>
> "Hai chiếc iPhone 16 Pro 1TB cuối cùng hiện **'đã giữ'** từ tuần trước. Đơn giữ chúng chưa bao giờ được thanh toán. Job huỷ đơn
> quá hạn (Lab 22, `POST /orders/cancel-overdue`) đã huỷ đơn, nhưng **tồn kho vẫn bị khoá**. Ba khách khác muốn mua mà hệ thống báo hết hàng."
>
> Bình luận của Tú (dev Ordering): "Mình tra rồi. Hôm đó RabbitMQ restart đúng lúc lệnh huỷ đơn quá hạn chạy. Event `OrderCancelled` vào
> dead-letter queue, không ai xử lý lại. Inventory **không biết** đơn đã huỷ. Mà kể cả không mất event: Inventory tự nghe từng event
> của Ordering (choreography), nên muốn biết một đơn đang ở bước nào thì phải đọc log của cả hai module."
>
> Bình luận của chị Minh (Tech Lead): "Quy trình 'giữ hàng → chờ tiền → giao' cần một **chủ sở hữu**:
> 1. Một chỗ duy nhất biết đơn đang ở bước nào, đọc được bằng SQL.
> 2. Mỗi bước có **bước bù trừ** (compensation): hết hàng → huỷ đơn; quá hạn trả tiền → huỷ đơn **và** trả hàng; đã trả tiền mà
>    mất hàng → hoàn tiền.
> 3. **Hàng chỉ được giữ có hạn**: process có chết thì tồn kho cũng tự mở lại.
> 4. Message đến **trễ, trùng hoặc sai thứ tự** không được làm hỏng gì."

**Bạn sẽ học:**
- **Saga**: chuỗi local transaction, mỗi bước có **compensating action**. Hai kiểu phối hợp: **choreography** và **orchestration**.
- **Process Manager**: một object có trạng thái, nhận message và quyết định bước tiếp theo.
- Saga state = **state machine dạng dữ liệu** (giống `OrderLifecycle` của Lab 21). Message không có dòng trong bảng chuyển trạng
  thái thì bị bỏ qua.
- **Timeout** như một message hẹn giờ (`TimeoutMessage`).
- **Reservation pattern**: giữ hàng là một *lease* có hạn, không phải khoá vĩnh viễn.
- **Wolverine saga**: `Saga`, `Start`/`Handle`/`NotFound`, `[SagaIdentityFrom]`, `MarkCompleted()`, lưu state JSON trong PostgreSQL.
- Chuyển từ event sang **command + reply** giữa hai module, và vì sao Inventory không còn phụ thuộc Ordering.

## 🔍 Vì sao vấn đề này xảy ra

### Không có transaction nào trải qua hai module

Lab 27 tách Ordering và Inventory thành hai module. Mỗi module có database (schema) riêng. Từ Lab 28, "đặt đơn" và "giữ hàng" là
**hai transaction**, nối với nhau bằng message. 2PC (distributed transaction) không phải là lựa chọn: broker và database không
cùng tham gia một transaction, và 2PC khoá tài nguyên của nhiều bên trong lúc chờ.

Vậy khi bước sau thất bại, bước trước **đã commit rồi**. Không có rollback. Chỉ còn cách chạy **một transaction khác để hoàn tác về mặt
nghiệp vụ**: đó là compensating transaction. Nó không trả dữ liệu về trạng thái cũ (có thể đã có người khác thay đổi). Nó làm điều
ngược lại *theo nghĩa nghiệp vụ*: huỷ đơn, trả hàng, hoàn tiền.

### Choreography: không ai sở hữu quy trình

Đến Lab 30, Inventory **tự nghe** `OrderPlaced` để giữ hàng và `OrderCancelled` để trả hàng. Cách này đơn giản khi có hai bước. Khi
quy trình dài ra thì nó yếu ở ba chỗ:

| Câu hỏi | Choreography trả lời |
|---|---|
| Đơn X đang ở bước nào? | Ghép log của mọi module lại |
| Quá 24h chưa trả tiền thì ai trả hàng? | Mỗi bên phải tự có job, tự biết luật của bên kia |
| Mất một event thì sao? | Không ai nhận ra: không có ai **chờ** event đó |

### Giữ hàng không hạn = khoá vĩnh viễn

Chỉ cần **một** message bù trừ bị mất (dead-letter, bug, process chết) là tồn kho bị khoá mãi. Trong hệ phân tán, "một message bị
mất" là chuyện chắc chắn sẽ xảy ra. Vì vậy cần một **lưới an toàn** không phụ thuộc message: hàng giữ có hạn, quá hạn tự mở lại.

## 🛠️ Giải quyết

Thêm một **process manager** `OrderFulfilment` (Wolverine saga) trong `Ordering.Infrastructure`, mỗi đơn hàng một instance. Nó gửi
**command** cho Inventory và chờ **reply**:

```
OrderPlaced ─▶ ReserveStock ──┬─▶ ReservationMade    → hẹn PaymentDeadline (24h)
                              └─▶ ReservationRefused → huỷ đơn (OutOfStock)                    [bù trừ]
OrderPaid   ─▶ ConfirmReservation ─┬─▶ ReservationConfirmed → ReadyToShip ✔
                                   └─▶ ReservationLost      → hoàn tiền                        [bù trừ]
PaymentDeadline ─▶ huỷ đơn (OverduePayment) rồi ReleaseStock                                   [bù trừ]
OrderCancelled  ─▶ ReleaseStock                                                                [bù trừ]
```

| Phần | Ở đâu | Biết gì | Không biết gì |
|---|---|---|---|
| **State machine** | `Application/Fulfilment/FulfilmentLifecycle.cs` | Bước nào + trigger nào → bước nào | Wolverine, message |
| **Saga** (process manager) | `Infrastructure/Fulfilment/OrderFulfilment.cs` | Bước đi nào gửi command nào, bù trừ ra sao | Luật huỷ đơn, luật tồn kho |
| **Use case** | `CancelOrderForFulfilment`, `RefundOrder` (Lab 21) | Luật của `Order` (policy huỷ quá hạn…) | Saga |
| **Inventory** | `StockCommandHandlers.cs` | Giữ / xác nhận / trả hàng, hạn giữ | Ordering (kể cả `Ordering.Contracts`) |
| **Hợp đồng** | `Inventory.Contracts/StockMessages.cs` | Command + reply giữa hai module | — |

### Bước 1: State machine trước, Wolverine sau

`FulfilmentLifecycle` là **bảng chuyển trạng thái dạng dữ liệu**, đúng kiểu `OrderLifecycle` của Lab 21:

```csharp
public static readonly IReadOnlyList<Transition> Transitions =
[
    new(ReservingStock,  StockReserved,    AwaitingPayment),
    new(ReservingStock,  StockUnavailable, Cancelled),
    new(ReservingStock,  PaymentReceived,  ConfirmingStock),   // khách trả nhanh hơn reply của kho
    new(ReservingStock,  OrderCancelled,   Cancelled),
    new(AwaitingPayment, PaymentReceived,  ConfirmingStock),
    new(AwaitingPayment, PaymentOverdue,   Cancelled),
    new(AwaitingPayment, OrderCancelled,   Cancelled),
    new(ConfirmingStock, StockConfirmed,   ReadyToShip),
    new(ConfirmingStock, StockLost,        Refunded),
];
```

Message đến **trễ, trùng hoặc sai thứ tự** sẽ không có dòng nào khớp → `Next()` trả `null` → saga bỏ qua. Ví dụ: `PaymentDeadline` đến
khi đơn đã ở `ConfirmingStock`, hoặc `ReservationMade` đến lần thứ hai. Đây là cách saga đúng mà **không cần khoá**. Test
`Every_step_can_be_reached_and_every_unfinished_step_has_a_way_out` kiểm tra rằng bước nào chưa kết thúc cũng có đường bù trừ.

`FulfilmentStep` được lưu **bằng tên** (`JsonStringEnumConverter`): đọc được bằng SQL, và đổi thứ tự enum không làm sai process đang chạy.

### Bước 2: Inventory trả lời command, không nghe event nữa

`OrderingEventHandlers.cs` bị xoá. Thay vào đó là ba handler (`IIntegrationCommandHandler<TCommand, TReply>`, interface mới trong
BuildingBlocks):

```csharp
public async Task<StockReply> HandleAsync(ReserveStock command, CancellationToken ct = default)
{
    var items = await StockLines.LoadAsync(stock, command.Items, ct);

    if (!await inbox.TryStartAsync(command.CommandId, nameof(ReserveStockHandler), ct))
        return /* trả lời lại từ trạng thái hiện tại */;

    StockLines.ReleaseExpired(items.Values, clock.GetUtcNow());   // Reservation pattern: hết hạn thì mở lại
    if (StockLines.FirstProblem(items, command.OrderId, command.Items) is { } problem)
    {
        await unitOfWork.SaveChangesAsync(ct);
        return new ReservationRefused(command.OrderId, problem);   // tất cả hoặc không gì cả
    }
    foreach (var line in command.Items)
        items[new Sku(line.Sku)].Reserve(command.OrderId, new Quantity(line.Quantity), command.HoldUntil);
    await unitOfWork.SaveChangesAsync(ct);
    return new ReservationMade(command.OrderId, command.Items, command.HoldUntil);
}
```

Hai điểm quan trọng:
- **Command bị gửi lại vẫn được trả lời.** Inbox chặn việc giữ hàng lần hai. Nhưng reply lần đầu có thể chính là thứ bị mất (crash sau
  commit, trước khi gửi). Vì vậy handler trả lời lại từ trạng thái hiện tại, thay vì im lặng.
- **Hướng phụ thuộc đảo lại.** Inventory chỉ biết `Inventory.Contracts`. Ordering hỏi, Inventory trả lời cho bất kỳ ai hỏi. Test kiến
  trúc `Inventory_no_longer_knows_Ordering` giữ điều này.

### Bước 3: Reservation pattern trong `StockItem`

```csharp
public sealed record Reservation(Guid OrderId, int Quantity, DateTimeOffset? HoldUntil = null)
{
    public bool HasExpired(DateTimeOffset now) => HoldUntil is { } until && now >= until;
}
```

- `Reserve(orderId, qty, holdUntil)`: giữ có hạn.
- `Confirm(orderId, qty)`: đơn đã trả tiền → `HoldUntil = null` (giữ tới khi giao). Nếu hold đã hết hạn mà hàng **còn** thì giữ lại;
  hàng đã bán cho người khác thì thất bại → `ReservationLost`.
- `ReleaseExpired(now)`: **lazy expiry**. Hold hết hạn được gỡ ngay trước mỗi quyết định, không cần job.

Hạn giữ = `OccurredAt + 24h + HoldGrace (1h)`. Inventory giữ **lâu hơn** hạn trả tiền một chút: bình thường deadline của saga thắng (huỷ
đơn trước, trả hàng sau). Hạn giữ chỉ là lưới an toàn khi saga chết.

Reservations nằm trong **một cột jsonb**, nên migration `ReservationHoldUntil` không đổi bảng nào. Hàng cũ không có key `HoldUntil` sẽ
đọc ra `null` (= giữ tới khi giao, như trước). Migration chỉ để model snapshot của EF Core khớp với code.

### Bước 4: Saga `OrderFulfilment`

```csharp
public sealed class OrderFulfilment : Saga
{
    public Guid Id { get; set; }                 // = OrderId
    public FulfilmentStep Step { get; set; }
    public List<StockLine> Items { get; set; } = [];
    public DateTimeOffset HoldUntil { get; set; }

    public static async Task<(OrderFulfilment, OutgoingMessages)> StartAsync(OrderPlacedIntegrationEvent placed, ...)
    {
        // OrderPlaced gửi lại SAU khi đơn đã huỷ (saga đã bị xoá) không được giữ hàng lần nữa:
        if (await dispatcher.QueryAsync(new GetOrderByIdQuery(placed.OrderId)) is not { Status: "AwaitingPayment" })
        { saga.MarkCompleted(); return (saga, []); }
        // CommandId = EventId: cùng một OrderPlaced luôn sinh ra CÙNG một ReserveStock (inbox của Inventory).
        return (saga, [new ReserveStock(placed.EventId, placed.OrderId, saga.Items, saga.HoldUntil)]);
    }

    public OutgoingMessages Handle([SagaIdentityFrom(nameof(ReservationMade.OrderId))] ReservationMade made, ...) =>
        Move(FulfilmentTrigger.StockReserved, logger) ? [new PaymentDeadline(Id)] : [];
    ...
}
```

- **Correlation**: reply của Inventory không có property `Id`, nên dùng `[SagaIdentityFrom(nameof(X.OrderId))]` trên tham số.
  `PaymentDeadline(Guid Id)` thì khớp theo quy ước tên `Id`.
- **Timeout**: `record PaymentDeadline(Guid Id) : TimeoutMessage(24h)`. Saga trả nó như message cascading, Wolverine lên lịch gửi lại
  cho chính saga sau 24h.
- **Bù trừ theo thứ tự ngược**: khi `PaymentDeadline` đến, saga **huỷ đơn trước** (policy `OverduePaymentCancellation` của Lab 22 vẫn có
  quyền từ chối, ví dụ khách vừa trả tiền), **rồi mới** trả hàng. Làm ngược lại thì có thể trả hàng của một đơn vừa được thanh toán.
- **Bước không hoàn tác được** (tiền đã chuyển, điểm *pivot*) thì bù trừ bằng một hành động khác: `ReservationLost` → `RefundOrderCommand`.
- **`NotFound`**: `ReservationMade` đến khi saga đã kết thúc (đơn huỷ trong lúc chờ kho) → trả `ReleaseStock` ngay. Các message khác cho
  saga đã mất thì bỏ qua. `TimeoutMessage` cho saga đã mất thì Wolverine tự bỏ.
- **`MarkCompleted()`** khi bước là final (`ReadyToShip`, `Cancelled`, `Refunded`) → Wolverine xoá state.
- Saga **không chứa luật nghiệp vụ** nào: chỉ gửi command qua `IDispatcher` (use case) và message cho Inventory.

### Bước 5: Đường đi của message

`OrderingMessaging.RunOrderFulfilment(settings)`:
- `Discovery.IncludeType<OrderFulfilment>()` (lab tắt conventional discovery từ Lab 29).
- Có PostgreSQL: `opts.AddSagaType<OrderFulfilment>("order_fulfilment")` → bảng `wolverine.order_fulfilment(id, body jsonb, version, …)`,
  tự tạo khi khởi động, kiểm tra version mỗi lần lưu (optimistic concurrency → `SagaConcurrencyException`, được retry).
- RabbitMQ: event của Ordering → queue `ordering.fulfilment`; command → `inventory.commands`; reply → exchange `inventory.replies` →
  queue `ordering.stock-replies`. Mỗi queue `ListenerCount(1)`.
- Trong process: một local queue `ordering.fulfilment` **sequential** cho mọi message của saga.
- `PaymentDeadline` luôn đi local queue: timeout không rời process (durable thì nằm trong bảng envelope của Wolverine, sống qua restart).

`OrderPaid` giờ cũng được publish thành `OrderPaidIntegrationEvent` (qua outbox như mọi integration event) vì saga cần chờ nó.

### Bước 6: Test

| Test | Kiểm tra |
|---|---|
| `FulfilmentLifecycleTests` (14) | Từng dòng của bảng; message trễ/trùng/sai thứ tự không có bước đi; mỗi bước chưa xong đều có lối bù trừ |
| `FulfilmentSagaTests` (10) | Saga chạy thật trong Wolverine (in-memory): hạn giữ = deadline + grace; trả tiền → `ReadyToShip`; quá hạn → huỷ + trả hàng; **khách khác mua được** sau deadline; deadline của đơn đã trả bị bỏ; deadline đến sớm bị policy từ chối; hết hàng → huỷ đơn; hold hết hạn + bán mất → hoàn tiền; hold đến trễ → trả ngay; khách huỷ → trả hàng |
| `InventoryModuleTests` (+9) | Command handler: tất cả-hoặc-không, gửi lại vẫn được trả lời, hold hết hạn thì bán lại được, confirm giữ qua hạn, confirm sau hạn |
| `WolverineOutboxTests` (PostgreSQL) | State saga là một dòng JSON trong `wolverine.order_fulfilment`, `"Step": "AwaitingPayment"`, bị xoá khi kết thúc; inbox theo `CommandId` |
| `PostgresApiTests` (RabbitMQ) | `OrderPlaced` → `ordering.fulfilment`, `ReserveStock` → `inventory.commands`, `ReservationMade` → `ordering.stock-replies` |
| `ModuleBoundaryTests.Inventory_no_longer_knows_Ordering` | Không assembly Inventory nào tham chiếu Ordering |

Test deadline không chờ 24h. Nó tua `FakeTimeProvider` rồi **`InvokeAsync(new PaymentDeadline(id))`**, như scheduler làm khi tới giờ.
Lưu ý: `PublishAsync` một `TimeoutMessage` sẽ lại **lên lịch** nó (delay đi kèm message).

### `start/`: bạn làm gì

`start/` = `solution/` với 5 `// TODO Lab 31`. State machine, command handler và đường đi message đã có sẵn để bạn đọc.

1. `OrderFulfilment.Handle(PaymentDeadline)`: huỷ đơn **rồi** trả hàng (đây là bug của ticket).
2. `OrderFulfilment.Handle(ReservationRefused)`: hết hàng → huỷ đơn.
3. `OrderFulfilment.Handle(ReservationLost)`: đã trả tiền mà mất hàng → hoàn tiền.
4. `OrderFulfilment.NotFound(ReservationMade)`: hold đến khi saga đã kết thúc → trả hàng.
5. `StockItem.ReleaseExpired`: Reservation pattern.

Ban đầu: build xanh, **7 test đỏ**. Làm xong cả 5 → xanh hết.

## ⚖️ So sánh phương án

### Choreography hay orchestration?

| | Choreography (Lab 27–30) | Orchestration (lab này) |
|---|---|---|
| Ai biết quy trình | Không ai, rải rác ở các handler | Saga, một file |
| Thêm bước | Sửa nhiều module, dễ sinh vòng phụ thuộc | Thêm dòng trong bảng + một handler |
| Trạng thái một đơn | Ghép log | Một dòng SQL |
| Timeout / bù trừ | Mỗi bên tự lo | Saga lo |
| Phụ thuộc | Bên nghe phụ thuộc hợp đồng của bên phát | Bên điều phối phụ thuộc hợp đồng của bên làm |
| Nhược | Khó theo dõi, test tích hợp cần mọi bên | Thêm một thành phần, có nguy cơ thành "god service" chứa luật của người khác |
| Hợp khi | 2–3 bước, ít bên, không cần timeout | Nhiều bước, có timeout, có bù trừ, cần biết trạng thái |

Có thể trộn hai cách: event để **báo tin** (ai quan tâm thì nghe), command để **giao việc** trong một quy trình có chủ.

### Wolverine saga hay tự viết process manager?

| Cách | Ưu | Nhược |
|---|---|---|
| **Wolverine saga** (lab này) | Lưu state, correlation, timeout, `NotFound`, optimistic concurrency có sẵn | Quy ước theo tên method; phải biết luật của framework (vd. không `InvokeAsync` cùng saga trong handler) |
| Tự viết: bảng `Fulfilments` + handler thường | Hiểu rõ từng dòng | Tự làm correlation, khoá/version, timeout (job hoặc scheduled message), xoá state |
| Workflow engine (Temporal, Durable Functions, Step Functions) | Quy trình rất dài, nhiều nhánh, có UI theo dõi | Thêm hạ tầng, mô hình lập trình khác |

Dù chọn cách nào, giữ **state machine thuần** (`FulfilmentLifecycle`) tách khỏi framework: đổi framework không phải viết lại luật chuyển bước.

### State saga lưu ở đâu?

| Cách | Khi nào |
|---|---|
| In-memory | Test, demo. Mất khi restart: quy trình chờ 24h **không** dùng được |
| **Lightweight JSON table** (PostgreSQL, lab này) | Đã có PostgreSQL + Wolverine; state nhỏ; đọc được bằng SQL |
| EF Core entity / Marten document | Muốn query state như dữ liệu nghiệp vụ, hoặc đã dùng Marten (Lab 32) |

### Timeout bằng scheduled message hay job quét?

| Cách | Ưu | Nhược |
|---|---|---|
| **`TimeoutMessage`** (lab này) | Đúng giờ từng đơn; nằm trong saga; durable qua restart | Cần scheduler bền (bảng envelope); đổi luật 24h không áp dụng cho message đã hẹn |
| Job quét định kỳ (Lab 22) | Đơn giản, đổi luật áp dụng ngay, tự phục hồi | Trễ tới một chu kỳ; truy vấn nặng khi nhiều đơn |

Lab này **giữ cả hai**: `POST /orders/cancel-overdue` (Lab 22/26, do scheduler gọi) vẫn huỷ đơn quá hạn. Khi đó saga nhận
`OrderCancelled` và trả hàng. Hạn giữ hàng là lớp an toàn
thứ ba. Mỗi lớp bắt được lỗi của lớp khác.

### Hết hàng khi giữ: huỷ đơn hay chờ?

Lab này huỷ đơn ngay (`OutOfStockCancellation`). Ngoài đời có thể đặt hàng chờ (backorder), đề xuất sản phẩm thay thế, hoặc hỏi khách.
Azure Compensating Transaction khuyên: không phải lỗi nào cũng cần bù trừ toàn bộ, và quyết định có tác động lớn nên có con người tham gia.

## 💥 Break & Fix

Cả bốn kịch bản đã chạy thật trên bản copy của `solution/` (bộ test nhanh, 614–615 test).

**Kịch bản 1 (từ SPEC): thanh toán không đến, nhưng không trả hàng.** Trong `Handle(PaymentDeadline)`, sau `Move(...)`:

```csharp
return [];   // thay cho [Release(Guid.CreateVersion7(), "Payment not received in time")]
```

```
total: 615, failed: 2
FulfilmentSagaTests.No_payment_by_the_deadline_cancels_the_order_and_releases_the_stock
FulfilmentSagaTests.After_the_deadline_the_last_units_can_be_sold_to_someone_else
```

Đây đúng là ticket: đơn đã `Cancelled`, saga đã xoá (bước final), nhưng 2 chiếc PRO-1TB vẫn "đã giữ". Khách tiếp theo nhận
`inventory.insufficient_stock`. Hạn giữ (25h) sẽ mở lại sau 1h, nên đây là lý do test kiểm tra **ngay sau** deadline. Không có
Reservation pattern thì khoá này là vĩnh viễn. **Fix:** compensation phải là một phần của bước đi, không phải việc "làm sau".

**Kịch bản 2: trả hàng trước, huỷ đơn sau.** Gửi `ReleaseStock` qua `IMessageBus` trước khi gọi `CancelOrderForFulfilmentCommand`:

```
failed: 1 — FulfilmentSagaTests.A_deadline_that_comes_too_early_is_refused_by_the_cancellation_policy
```

Deadline đến sớm (scheduler lệch giờ, hoặc khách vừa trả tiền): policy từ chối huỷ, đơn vẫn chờ tiền… nhưng hàng đã trả. Bù trừ phải
theo **thứ tự ngược**, và bước có thể bị từ chối thì làm trước. **Fix:** huỷ đơn trước, chỉ trả hàng khi huỷ thành công.

**Kịch bản 3: bỏ `NotFound(ReservationMade)`** (thành method rỗng):

```
failed: 1 — FulfilmentSagaTests.A_hold_that_arrives_after_the_fulfilment_ended_is_given_straight_back
```

Khách huỷ đơn trong lúc kho đang giữ hàng: `OrderCancelled` đến saga trước, saga trả hàng (chưa có gì) rồi kết thúc. Sau đó
`ReservationMade` mới đến, không còn ai nhận, hàng bị giữ cho một đơn đã huỷ. **Fix:** message "có tác dụng phụ" đến trễ thì phải bù trừ.

**Kịch bản 4: Inventory không gỡ hold hết hạn** (bỏ `StockLines.ReleaseExpired` trong `ReserveStockHandler`):

```
failed: 2
InventoryModuleTests.A_hold_nobody_confirms_expires_and_the_units_can_be_sold_again
InventoryModuleTests.An_expired_hold_whose_units_were_sold_meanwhile_is_lost
```

Hold có `HoldUntil` nhưng không ai tôn trọng nó: lưới an toàn mất. **Fix:** gỡ hold hết hạn trước mỗi quyết định (lazy), hoặc thêm job dọn.

## 🔭 Quan sát

1. Bật PostgreSQL + RabbitMQ (`docker compose up -d` ở gốc repo), chạy API:

   ```powershell
   dotnet run --project labs/31-saga-process-manager/solution/src/ShopFlow.Bootstrapper
   ```

2. Tạo đơn (`POST /api/v1/orders`). Mở RabbitMQ management (`http://localhost:15672`): queue `ordering.fulfilment`,
   `inventory.commands`, `ordering.stock-replies` mỗi cái nhận một message.
3. Xem state của saga:

   ```sql
   SELECT id, body->>'Step' AS step, body->>'HoldUntil' AS hold_until, version FROM wolverine.order_fulfilment;
   ```

   → `AwaitingPayment`. Cột `version` tăng mỗi lần saga được lưu.
4. Timeout đã hẹn nằm trong bảng envelope của Wolverine: `SELECT * FROM wolverine.wolverine_incoming_envelopes;` → một
   `PaymentDeadline` đang chờ tới giờ (24h sau).
5. Huỷ đơn (`POST /api/v1/orders/{id}/cancel`, như Lab 26) → dòng saga biến mất, `GET /api/v1/inventory/{sku}` → `reserved` giảm lại.
6. Xem log: `Fulfilment of order … : PaymentOverdue ignored in step …` khi một message không có bước đi.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/31-saga-process-manager/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/31-saga-process-manager/solution/ShopFlow.slnx
```

- Không Docker: **615/615** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **657/657** xanh.
- `start/`: build xanh, **7** test nhanh đỏ (5 TODO).

## 🎤 Góc phỏng vấn

**1. Saga là gì? Khác distributed transaction thế nào?**
Saga là một chuỗi **local transaction**, mỗi cái commit ngay trong một service/module. Bước sau thất bại thì chạy **compensating
transaction** cho các bước trước. 2PC giữ khoá trên mọi bên cho tới khi tất cả đồng ý (atomic, isolated nhưng chậm, dễ kẹt, broker
thường không hỗ trợ). Saga chỉ cho **eventual consistency** và **không có isolation**: người khác có thể thấy trạng thái giữa chừng.

**2. Choreography và orchestration: chọn thế nào?**
Choreography: mỗi bên nghe event và tự phản ứng. Đơn giản, không có điểm trung tâm, nhưng quy trình khó nhìn thấy, dễ có vòng phụ
thuộc. Orchestration: một process manager gửi command, chờ reply, giữ state. Dễ theo dõi, có chỗ cho timeout và bù trừ, nhưng thêm một
thành phần và có nguy cơ nó ôm luật của người khác. Ít bước thì choreography; nhiều bước, có timeout/bù trừ thì orchestration.

**3. Compensating transaction có phải rollback không?**
Không. Rollback trả dữ liệu về như cũ. Compensation là một hành động **nghiệp vụ** mới (huỷ đơn, trả hàng, hoàn tiền), có thể bị từ chối,
có thể thất bại và phải retry → phải **idempotent**. Nó cũng không xoá được dấu vết: đơn vẫn có lịch sử "đã huỷ".

**4. Pivot transaction là gì?**
Bước "không quay lại được" (Azure Saga pattern). Trước nó là các bước **compensable**, sau nó là các bước **retryable** (phải retry tới
khi xong). Ở ShopFlow: thanh toán. Trước khi trả tiền, mọi thứ huỷ được. Sau đó, mất hàng thì không "huỷ thanh toán" mà **hoàn tiền**.

**5. Message đến trùng hoặc sai thứ tự thì saga xử lý sao?**
State machine: mỗi bước chỉ chấp nhận một số trigger, cái khác bị bỏ qua. Command có id ổn định (`CommandId = EventId`) để phía nhận
dùng inbox. Phía nhận trả lời lại từ trạng thái hiện tại khi bị hỏi lại. Message cho saga đã kết thúc thì xử lý bằng `NotFound` (bù trừ
nếu nó có tác dụng phụ, bỏ qua nếu không).

**6. Reservation pattern là gì, vì sao cần khi đã có saga?**
Giữ tài nguyên **có hạn** (lease) thay vì khoá: hết hạn mà chưa xác nhận thì tự mở. Saga có thể chết, message bù trừ có thể mất, bug có
thể xảy ra. Hạn giữ là lưới an toàn không phụ thuộc vào việc ai đó nhớ trả lại. Hạn giữ nên dài hơn timeout của saga một chút để
đường chính (saga bù trừ) thường thắng.

**7. Timeout trong saga làm thế nào?**
Một message hẹn giờ gửi cho chính saga (`TimeoutMessage` trong Wolverine, `RequestTimeout` trong NServiceBus/MassTransit). Tới giờ thì
saga xử lý như message thường. Nếu saga đã chuyển bước thì timeout không có dòng chuyển trạng thái → bỏ qua. Không dùng `Task.Delay`
hay timer trong bộ nhớ: restart là mất.

**8. Lỗi khi bù trừ thì sao?**
Retry (compensation phải idempotent). Retry không được thì dead-letter + cảnh báo cho người xử lý. Ghi lại đủ thông tin để
correlate thao tác gốc với bù trừ. Có thứ không tự động bù trừ được (hàng đã giao), lúc đó cần quy trình thủ công.

**9. Saga có chứa business rule không?**
Không nên. Saga quyết định **thứ tự** và **ai làm gì**, còn luật thì giữ ở aggregate/use case. Ví dụ "24h chưa trả thì huỷ được" là của
`OverduePaymentCancellation`. Saga chỉ hỏi, và policy có quyền nói không. Nếu saga tự kiểm tra luật thì luật bị nhân đôi và lệch nhau.

**10. Saga thiếu isolation gây ra vấn đề gì, xử lý thế nào?**
Lost update, dirty read, fuzzy read: người khác thấy/sửa dữ liệu ở trạng thái giữa chừng. Countermeasure: **semantic lock** (đánh dấu
"đang giữ", như reservation), **commutative update**, **pessimistic view** (sắp xếp bước để dữ liệu dễ bị đọc bẩn nằm sau pivot),
**reread value** trước khi cập nhật, **version** (optimistic concurrency của bảng saga).

## 📚 Đọc thêm

- ⭐ [Saga design pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/saga) — local
  transaction + compensation; compensable / pivot / retryable; choreography vs orchestration (ưu, nhược); data anomaly và countermeasure.
- ⭐ [Compensating Transaction pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/compensating-transaction)
  — vì sao bù trừ không phải rollback, idempotent, thứ tự không nhất thiết đảo ngược, timeout, điểm không quay lại, con người tham gia.
- [Pattern: Saga — microservices.io (Chris Richardson)](https://microservices.io/patterns/data/saga.html) — vấn đề "2PC không phải lựa chọn",
  hai kiểu phối hợp, thiếu rollback tự động và thiếu isolation, phải cập nhật DB + publish message nguyên tử (outbox, Lab 28).
- [Sagas — Wolverine](https://wolverinefx.net/guide/durability/sagas.html) — `Saga`, Start/Handle/NotFound, thứ tự tìm saga identity,
  `MarkCompleted`, `TimeoutMessage`, lightweight saga storage, optimistic concurrency.
- [Life Beyond Distributed Transactions: An Implementation Primer — Jimmy Bogard](https://www.jimmybogard.com/life-beyond-transactions-implementation-primer/)
  — transaction chỉ trên một entity; lưu "ý định" gửi message cùng entity (Pat Helland); hỏi nghiệp vụ "có cần ngay không?".

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Inventory_handles_a_command_delivered_twice_only_once` thỉnh thoảng đỏ khi chạy cả suite | `TrackActivity()` mặc định chờ 5s, chuỗi cascade chạy lâu hơn khi máy bận (nhiều container) | `TrackActivity(TimeSpan.FromSeconds(30))` (sửa 2026-12-20, giống Lab 35) |
| `UnknownSagaException` khi reply đến | Saga đã `MarkCompleted` (hoặc chưa tạo), không có `NotFound` | Thêm `static NotFound(Msg)`: bù trừ hoặc bỏ qua |
| `IndeterminateSagaStateIdException` | Message không có `Id`/`{Saga}Id`/`SagaId` | `[SagaIdentityFrom(nameof(Msg.OrderId))]` trên tham số |
| Saga không bao giờ chạy | Tắt conventional discovery (Lab 29) mà quên include | `opts.Discovery.IncludeType<OrderFulfilment>()` |
| Test publish `PaymentDeadline` mà không có gì xảy ra | `PublishAsync` một `TimeoutMessage` lại **lên lịch** nó sau 24h | Test: tua đồng hồ rồi `InvokeAsync` |
| Deadline tới mà đơn không huỷ | Đơn tạo bằng `Place()` không có `PlacedAt` → policy coi là chưa quá hạn | Đặt `PlacedAt` theo `TimeProvider` |
| Tồn kho khoá sau khi đơn huỷ | Bù trừ không trả hàng (💥 1), hoặc reply trễ không ai nhận (💥 3) | Release là một phần của bước đi; `NotFound(ReservationMade)` |
| Hàng giữ mãi khi saga chết | Không có hạn giữ, hoặc không ai gỡ hold hết hạn (💥 4) | Reservation pattern + `ReleaseExpired` |
| `SagaConcurrencyException` trong log | Hai message cùng saga xử lý song song (hai queue) | Bình thường: Wolverine retry; giảm bằng `ListenerCount(1)`/queue sequential |
| `OrderPlaced` gửi lại giữ hàng của đơn đã huỷ | Start không kiểm tra trạng thái đơn | Start đọc đơn; không `AwaitingPayment` → `MarkCompleted`, không gửi gì |
| State saga đọc ra `"Step": 1` | Enum lưu bằng số | `[JsonConverter(typeof(JsonStringEnumConverter<FulfilmentStep>))]` |
| `PendingModelChangesWarning` khi migrate Inventory | `Reservation` thêm `HoldUntil` mà chưa có migration | `dotnet ef migrations add ReservationHoldUntil --context InventoryDbContext` |
| Test RabbitMQ thấy 2 `ReserveStock` | Host test dùng chung, message của test khác còn đang chạy | Lọc theo `OrderId` của test |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
