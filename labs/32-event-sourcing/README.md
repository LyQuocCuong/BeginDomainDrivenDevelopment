# Lab 32 — Event Sourcing: "Kế toán hỏi: vì sao tồn kho SKU này = 7?"

> Module 5 · ~4–5 giờ · Yêu cầu: Lab 27 (module Inventory), Lab 28 (inbox), Lab 31 (Reservation pattern) · Docker chỉ cần cho
> test PostgreSQL · Jira: `TECH-208`

## 🎫 Ticket

> **SF-3201** · Người báo: **chị Hạnh (Kế toán trưởng)** · Ưu tiên: **High**
>
> "Cuối tháng đối chiếu kho: sổ sách nói ốp lưng `CASE-01` còn **7** cái, kiểm đếm thực tế cũng ra 7. Nhưng tôi cần biết **vì sao** là
> 7: nhập bao nhiêu, giữ cho đơn nào, trả lại bao nhiêu, hỏng bao nhiêu. Hệ thống chỉ có một con số `OnHand = 7` trong bảng
> `inventory."StockItems"`, không có lịch sử. Kiểm toán sẽ hỏi câu này."
>
> Bình luận của anh Phúc (Trưởng kho): "Tháng trước kho nhập nhầm 10 thay vì 1. Bạn dev sửa thẳng con số trong database. Giờ
> không ai còn biết từng có lỗi nhập đó, cũng không biết ai sửa."
>
> Bình luận của chị Minh (Tech Lead): "Với tồn kho, **lịch sử chính là dữ liệu**. Ta chuyển `StockItem` sang **Event Sourcing**:
> 1. Không lưu con số nữa, chỉ lưu **chuỗi event** của từng SKU. Con số = cộng dồn các event.
> 2. Sửa sai bằng một **event mới** (`StockAdjusted`), không sửa event cũ.
> 3. Hai request ghi cùng lúc thì một cái phải thất bại (**optimistic concurrency theo version**), không được bán quá số hàng.
> 4. Event cũ phải đọc được mãi, kể cả khi ta đổi hình dạng event (**upcasting**)."

**Bạn sẽ học:**
- **Event Sourcing**: state = **fold** (cộng dồn) các event. Event store chỉ thêm vào (append-only), **một stream cho mỗi aggregate**.
- Tách **quyết định** (kiểm tra luật, raise event) khỏi **Apply** (chỉ áp dụng fact, không kiểm tra luật).
- **Optimistic concurrency theo version**: append kèm *expected version*.
- **Snapshot**: cache của fold, không phải nguồn sự thật.
- **Versioning event**: tên type là một phần schema, **upcaster** đọc event cũ theo hình dạng mới.
- **Marten** (MIT) làm event store trên PostgreSQL: `StartStream`, `Append(key, expectedVersion, …)`, `FetchStreamAsync`,
  `MapEventType`, `Upcast`.
- Khi nào **không** nên dùng Event Sourcing.

## 🔍 Vì sao vấn đề này xảy ra

### Lưu state là lưu kết quả, quên mất nguyên nhân

Từ Lab 27, `StockItem` được lưu như mọi entity: một dòng `OnHand = 7` và một cột jsonb các reservation. Mỗi lần nhập hàng, giữ hàng
hay trả hàng, EF Core **ghi đè** dòng đó. Kết quả đúng, nhưng **lý do** mất ngay lúc ghi. Ta có domain event (`StockReceived`,
`StockReserved`…) từ Lab 27, nhưng chúng chỉ được dispatch rồi bỏ. Không ai giữ lại.

Muốn trả lời "vì sao = 7" bằng mô hình cũ thì phải viết thêm bảng audit log. Hai nguồn dữ liệu (dòng state và bảng log) sẽ có ngày
lệch nhau: một UPDATE tay, một code path quên ghi log.

### Sửa thẳng con số = xoá bằng chứng

"Nhập nhầm 10, sửa thành 1" bằng `UPDATE` làm biến mất cả lỗi lẫn việc sửa. Kế toán thật không bao giờ tẩy sổ. Họ ghi một **bút
toán điều chỉnh**. Event Sourcing làm đúng như vậy: sự kiện đã xảy ra là **fact**, không sửa được. Sai thì thêm fact mới.

### Hai người cùng bán chiếc cuối cùng

Lab 27 dùng `xmin` của PostgreSQL làm concurrency token (cơ chế của Lab 18). Khi chỉ còn event, không còn dòng state để so `xmin`. Ta cần một cách khác để
phát hiện "ai đó đã ghi vào stream này sau khi tôi đọc": **version của stream**.

## 🛠️ Giải quyết

```
                       decide (luật)                 Apply (fact)
  command ──► StockItem.Reserve(...) ──► Raise(StockReserved) ──► state mới
                                               │
                                               ▼ unit of work
              Marten: Append("IP16-PRO-1TB", expectedVersion, [StockReserved])
                                               │
                inventory.mt_events  ◄─────────┘   (stream_id, version, type, data jsonb, timestamp)
                inventory.mt_streams                (id, version)
                inventory.mt_doc_stocksnapshot      (cache: state tại version N)
```

### Bước 1: `EventSourcedAggregate` (BuildingBlocks.Domain)

Một base class nhỏ, khoảng 60 dòng, không phụ thuộc Marten:

```csharp
protected void Raise(IDomainEvent domainEvent)
{
    Apply(domainEvent);          // state đổi QUA event, không có đường nào khác
    Version++;
    _pending.Add(domainEvent);   // unit of work sẽ append những event này
}

protected abstract void Apply(IDomainEvent domainEvent);       // chỉ fact, không luật, không đồng hồ
public void LoadFromHistory(IEnumerable<IDomainEvent> history) // fold: Apply từng event, Version++
public long PersistedVersion => Version - _pending.Count;      // version lúc load = expected version
```

Vì sao không dùng `AggregateRoot<TId>` của Lab 8? Identity của aggregate event-sourced chính là **key của stream** (ở đây là SKU, một
string). `StockItemId` (Guid) không còn cần thiết nên đã bỏ.

### Bước 2: Event là schema, `StockItem` là fold

`Inventory.Domain/StockEvents.cs` định nghĩa các event:

| Event | Ý nghĩa | Apply |
|---|---|---|
| `StockReceived(Sku, Quantity)` | nhập hàng | `OnHand += Quantity` |
| `StockReserved(Sku, OrderId, Quantity, HoldUntil)` | giữ cho đơn | thêm reservation |
| `StockReservationConfirmed(Sku, OrderId, Quantity)` | đơn đã trả tiền | `HoldUntil = null` |
| `ReservationReleased(Sku, OrderId, Quantity, Reason)` | trả lại (huỷ, bù trừ, hết hạn) | bỏ reservation |
| `StockAdjusted(Sku, Delta, Reason)` | điều chỉnh (kiểm kê, hỏng, nhập sai) | `OnHand += Delta` |

Event dùng **kiểu nguyên thuỷ** (`string Sku`, không dùng value object `Sku`). Event sống lâu hơn code xung quanh nó: value object có
thể đổi validation hoặc cách serialize, còn JSON đã lưu thì không đổi.

Hai luật quan trọng trong `StockItem`:

```csharp
public Result Adjust(int delta, AdjustmentReason reason)
{
    if (delta == 0) return InventoryErrors.NothingToAdjust(Sku);                      // luật: ở QUYẾT ĐỊNH
    if (OnHand + delta < 0) return InventoryErrors.AdjustmentBelowZero(Sku, delta, OnHand);
    Raise(new StockAdjusted(Sku.Value, delta, reason));                               // không tự sửa OnHand
    return Result.Success();
}

protected override void Apply(IDomainEvent domainEvent)
{
    switch (domainEvent)
    {
        case StockReceived received:
            OnHand += received.Quantity;   // KHÔNG new Quantity(...): luật hôm nay (≤ 999) không được từ chối fact hôm qua
            break;
        ...
```

`Available` giờ là `Math.Max(0, OnHand - Reserved)`. Kiểm kê có thể thấy **ít hơn** số đang giữ (hàng bị mất). Đó là fact, phải ghi
nhận được. Luật "không giữ quá số có" vẫn nằm ở `Reserve`/`CanReserve`.

### Bước 3: Repository = load snapshot + fold, Unit of Work = append

Port `IStockItemRepository` **không đổi**, nên mọi handler của Lab 27–31 vẫn chạy nguyên. Phía sau nó
(`Inventory.Infrastructure/EventSourcing.cs`):

```csharp
// EventSourcedStockItemRepository.FindAsync
var snapshot = await _store.FindSnapshotAsync(sku.Value, ct) is { IsCurrent: true } current ? current : null;
var events = await _store.ReadAsync(sku.Value, snapshot?.Version ?? 0, ct);   // chỉ event SAU snapshot
var item = snapshot is null ? StockItem.Track(sku) : StockItem.FromSnapshot(snapshot);
item.LoadFromHistory(events.Select(e => e.Event));

// EventSourcedInventoryUnitOfWork.SaveChangesAsync
store.Append(item.Sku.Value, item.PersistedVersion, item.DomainEvents.ToList());
if (snapshots.ShouldSnapshot(item.PersistedVersion, item.Version)) store.Store(item.ToSnapshot());
await store.CommitAsync(ct);   // một transaction: event + snapshot + inbox
```

`IStockEventStore` (internal) có hai adapter: **Marten** và **in-memory** (cho test nhanh). Adapter in-memory kiểm tra version y như
Marten, nên test concurrency có cùng ý nghĩa ở cả hai.

### Bước 4: Marten — stream theo SKU, type name tường minh, upcaster

`Inventory.Infrastructure/MartenEventStore.cs`:

```csharp
opts.DatabaseSchemaName = "inventory";                  // module giữ schema riêng (Lab 27)
opts.Events.StreamIdentity = StreamIdentity.AsString;   // stream key = "IP16-128"
opts.UseSystemTextJsonForSerialization(EnumStorage.AsString, Casing.CamelCase);

opts.Events.MapEventType<StockReceived>("stock_received");    // type name là SCHEMA: đổi tên class không làm mồ côi event
...
opts.Events.MapEventType<StockAdjusted>("stock_adjusted_v2");
opts.Events.Upcast<StockAdjusted>("stock_adjusted", JsonTransformations.Upcast(StockAdjustedV1.Upcast));
```

Câu chuyện versioning: bản đầu của màn hình kiểm kê ghi `StockAdjusted` v1 là `{ "sku", "quantity" }`, không có lý do. Kế toán đòi lý
do, đồng thời `quantity` (số lượng mới? hay chênh lệch?) dễ hiểu nhầm nên đổi thành `delta`. Đây là thay đổi **phá vỡ** (đổi tên field).
Vì vậy v2 được ghi dưới tên mới `stock_adjusted_v2`, còn event v1 được **upcast** khi đọc: `quantity → delta`, `reason = Unspecified`.
JSON đã lưu không bị đụng tới.

Optimistic concurrency:

```csharp
if (expectedVersion == 0) session.Events.StartStream(sku, data);              // stream đã có → ExistingStreamIdCollisionException
else session.Events.Append(sku, expectedVersion + data.Length, data);         // Marten: version SAU khi append
```

Theo tài liệu Marten, expected version là "the version the stream should be at *after* these events are appended". Hai lỗi
concurrency (`JasperFx.ConcurrencyException` và stream collision) cùng lỗi trùng inbox (`DocumentAlreadyExistsException`) được đổi thành
`ConcurrencyConflictException` của BuildingBlocks. Wolverine retry ngay exception này (Lab 29).

Inbox của Lab 28 giờ là **Marten document** (`InventoryInboxRecord`), lưu trong **cùng** session với event. Nhờ vậy "đã xử lý command"
và "event của command" commit cùng nhau.

### Bước 5: "Vì sao = 7?" — `GET /api/v1/inventory/{sku}/history`

`GetStockHistoryHandler` đọc stream và Apply **từng event một** bằng chính `StockItem`. Sau mỗi event, nó ghi lại `OnHand`, `Reserved`,
`Available`. Lịch sử và tồn kho hiện tại không thể lệch nhau vì chúng là **cùng một fold**.

```json
{ "sku": "CASE-01", "onHand": 898, "reserved": 0, "available": 898,
  "entries": [
    { "version": 1, "event": "StockReceived", "change": "+900 received",         "onHand": 900, ... },
    { "version": 2, "event": "StockAdjusted", "change": "-2 adjusted (Damaged)", "onHand": 898, ... } ] }
```

Điều chỉnh có endpoint riêng: `POST /api/v1/inventory/{sku}/adjustments` `{ "delta": -2, "reason": "Damaged" }`. Lý do
`Unspecified` bị từ chối, vì nó chỉ dành cho event v1 cũ.

### Bước 6: Hạ tầng thay đổi

- Inventory **bỏ EF Core** (`InventoryDbContext` và 3 migration). Thay bằng Marten 9.64.1. Marten tự tạo bảng trong schema `inventory`.
- `services.PrepareInventoryStoreAsync()` (dev/test) tạo bảng và ghi demo stock thành **event đầu tiên** của mỗi stream. Hàm này
  idempotent: chạy hai lần không ghi thêm gì.
- Architecture test mới: `Only_the_Inventory_infrastructure_knows_the_event_store`. Domain và Application không biết Marten.
- Database local cũ vẫn còn bảng `inventory."StockItems"` của Lab 27–31. Bảng đó không còn được dùng, có thể xoá.

### Bước 7: Test

| File | Loại | Kiểm tra |
|---|---|---|
| `EventSourcedStockItemTests` | nhanh | fold, decide → event, replay = state, correction, fact cũ > luật mới, snapshot + đuôi = full replay |
| `StockEventStoreTests` | nhanh | stream theo SKU, history "= 7", hai writer cùng version, snapshot mỗi 3 event, snapshot sai shape bị bỏ |
| `MartenEventStoreTests` | Docker | bảng Marten, JSON + type name thật, PostgreSQL từ chối writer thứ hai, StartStream trùng, **upcast v1** |
| `InventoryApiTests` | nhanh | `/history`, `/adjustments` (400 khi lý do vô nghĩa) |

### `start/`: bạn làm gì

`start/` = `solution/` với 6 `// TODO Lab 32` (5 việc). Base class, event, Marten config và test đã có sẵn.

1. `StockItem.Adjust` + nhánh `StockAdjusted` trong `Apply`: sửa sai bằng event mới.
2. `EventSourcedStockItemRepository.FindAsync`: load từ snapshot (chỉ khi `IsCurrent`).
3. `EventSourcedInventoryUnitOfWork`: lưu snapshot khi stream vượt mốc của `SnapshotPolicy`.
4. `InventoryEventStore.Configure`: đăng ký upcaster v1 → v2.
5. `MartenStockEventStore.Append`: truyền expected version.

Ban đầu: build xanh, **8 test nhanh đỏ** (việc 1–3). Việc 4–5 chỉ lộ ra ở test Docker (`MartenEventStoreTests`).

## ⚖️ So sánh phương án

### Event Sourcing hay lưu state (+ audit log)?

| | State + audit log | Event Sourcing |
|---|---|---|
| Nguồn sự thật | dòng state; log là phụ | event; state là phái sinh |
| "Vì sao = 7?" | nếu log đầy đủ và không lệch | luôn trả lời được, vì cùng một fold |
| Query "tất cả SKU còn < 10" | `WHERE` đơn giản | cần **projection** (Lab 33) |
| Đổi schema | migration dữ liệu | event bất biến → versioning, upcaster |
| Sửa sai | UPDATE | event bù trừ |
| Độ phức tạp | thấp | cao hơn: concurrency theo stream, snapshot, versioning, read model |

Chọn ES khi lịch sử **là** nghiệp vụ (kho, sổ cái, thanh toán, hồ sơ y tế), khi cần temporal query ("ngày 1/12 còn bao nhiêu?"), khi
cần dựng lại read model mới từ quá khứ.

### Khi nào KHÔNG dùng Event Sourcing

- CRUD đơn giản (danh mục, cấu hình, hồ sơ khách hàng): history không ai hỏi, ES chỉ thêm chi phí.
- Domain chưa rõ, event đổi liên tục: mỗi lần đổi là một version phải đọc được mãi.
- Dữ liệu cá nhân phải xoá được (GDPR): event bất biến. Cần thiết kế từ đầu (dữ liệu cá nhân để ngoài event store, hoặc
  crypto-shredding).
- Đội chưa quen eventual consistency và projection.

ES là quyết định **theo aggregate/bounded context**, không phải cho cả hệ thống. Ở ShopFlow chỉ `StockItem` dùng ES. `Order` và
`Customer` vẫn dùng EF Core.

### Marten, EventStoreDB hay tự viết?

| | Marten | EventStoreDB (KurrentDB) | Tự viết (bảng `events`) |
|---|---|---|---|
| Lưu trữ | PostgreSQL ta đã có | server riêng | DB có sẵn |
| Projection, async daemon | có (Lab 33) | có (subscription) | tự làm |
| Transaction chung với dữ liệu khác | có (cùng PostgreSQL) | không | có |
| License | MIT | xem license của Kurrent | — |
| Rủi ro | phụ thuộc thư viện, API đổi qua các major | thêm hạ tầng | bug concurrency, versioning tự lo |

Lab này dùng Marten vì nó chạy trên PostgreSQL sẵn có, có transaction chung với inbox, và là MIT. Vẫn giữ port `IStockEventStore` nhỏ
để thấy event store thật ra chỉ cần 4 việc: đọc stream từ một version, append kèm expected version, lưu snapshot, commit.

### Dùng `FetchForWriting` / `Snapshot<T>` của Marten hay tự viết repository?

Marten có `FetchForWriting<T>()` (tài liệu Marten khuyên dùng cho command handler: trả về aggregate kèm guard concurrency) và
`opts.Projections.Snapshot<T>(SnapshotLifecycle.Inline)` (Marten tự cập nhật snapshot). Cả hai cần aggregate có `Apply`/`Create`
**public** theo convention của Marten, tức là domain phải theo luật của thư viện. Lab này tự viết repository (khoảng 40 dòng) để
domain không phụ thuộc Marten và để bạn thấy rõ cơ chế. Trong dự án thật, dùng `FetchForWriting` là lựa chọn hợp lý.

### Snapshot: khi nào, bao lâu một lần?

- Stream ngắn (hầu hết SKU: vài chục event/tháng) → snapshot là chi phí thừa. Replay 50 event nhanh hơn một lần đọc document.
- Stream dài (SKU bán chạy, hàng nghìn event) → snapshot mỗi N event (`SnapshotPolicy(Every: 50)` mặc định; test dùng 3).
- Snapshot là **cache**: xoá được bất cứ lúc nào. Đổi `Apply` thì tăng `StockSnapshot.CurrentShape`, snapshot cũ bị bỏ qua và
  được dựng lại.
- Cách khác: thiết kế stream ngắn từ đầu ("closing the books": mỗi kỳ kế toán một stream mở bằng số dư đầu kỳ).

### Đổi event: version mới + upcaster, hay sửa dữ liệu đã lưu?

| Cách | Khi nào |
|---|---|
| Thêm field optional | thay đổi tương thích; deserializer bỏ qua hoặc cho giá trị mặc định |
| Type name mới + **upcaster** (lab này) | đổi tên/ý nghĩa field; event cũ vẫn đọc được, dữ liệu không đổi |
| Event type mới hẳn | ý nghĩa nghiệp vụ khác |
| Viết lại stream (copy-transform) | phương án cuối cùng; mất tính bất biến, phải dừng ghi |

## 💥 Break & Fix

Cả bốn kịch bản đã chạy thật trên bản copy của `solution/` (bộ test nhanh 637 test; kịch bản 1 và 4 chạy bộ đầy đủ 683 test, có Docker).

**Kịch bản 1 (từ SPEC): đổi shape event mà không upcast.** Trong `InventoryEventStore.Configure`, xoá dòng
`opts.Events.Upcast<StockAdjusted>(...)`:

```
total: 683, failed: 1
MartenEventStoreTests.Adjustments_written_last_month_in_the_v1_shape_are_upcast_when_read
  System.InvalidCastException : Unable to cast object of type 'StockAdjustedV1' to type 'ShopFlow.BuildingBlocks.Domain.IDomainEvent'
```

Stream `OLD-CASE` **không replay được nữa**: không load được item, không trả lời được lịch sử, không nhận thêm hàng. Lỗi cụ thể đến từ
việc Marten lưu cả tên kiểu .NET (`mt_dotnet_type`) cạnh type name. Không có upcaster thì nó tìm theo tên kiểu đó, và trong test
class v1 vẫn còn. Ở production, class cũ đã bị xoá, nên lỗi sẽ là `UnknownEventTypeException`. Bài học: **mọi event đã ghi phải đọc
được mãi**. Đổi shape thì phải có upcaster (hoặc type mới), và phải có test đọc event cũ.

**Kịch bản 2 (từ SPEC): "sửa quá khứ bằng tay".** Trong `StockItem.Adjust`, thay `Raise(new StockAdjusted(...))` bằng `OnHand += delta;`:

```
total: 637, failed: 5
EventSourcedStockItemTests.Replaying_the_events_of_the_decisions_gives_the_same_state
EventSourcedStockItemTests.A_correction_is_a_new_event_and_the_wrong_receipt_stays_in_the_history
StockEventStoreTests.The_history_explains_why_the_stock_is_7
StockEventStoreTests.A_snapshot_is_saved_when_a_stream_crosses_every_third_event
InventoryApiTests.The_history_explains_the_stock_after_a_damaged_unit_is_written_off
```

Con số trong bộ nhớ đổi, nhưng không có event nào được append. Lần load sau thì "điều chỉnh" biến mất. Đây cũng chính là điều xảy ra khi
ai đó `UPDATE inventory.mt_events` (xem 🔭 bước 5): store và lịch sử không còn khớp với nhau. **Trong ES, không có event thì việc đó
chưa từng xảy ra.**

**Kịch bản 3: `Apply` kiểm tra luật của hôm nay.** Trong `Apply(StockReceived)`, viết `OnHand += new Quantity(received.Quantity).Value;`:

```
total: 637, failed: 1
EventSourcedStockItemTests.Yesterdays_facts_replay_even_where_todays_rules_would_refuse_them
  ShopFlow.BuildingBlocks.Domain.DomainException : A quantity must be between 1 and 999.
```

Một pallet 1 200 cái nhập trước khi có luật "≤ 999" làm cả stream không load được nữa. Luật chỉ thuộc về **quyết định**. `Apply` chỉ
cộng.

**Kịch bản 4: append không kèm expected version.** Trong `MartenStockEventStore.Append`, viết `session.Events.Append(sku, data);`:

```
total: 683, failed: 1
MartenEventStoreTests.PostgreSQL_rejects_the_second_of_two_writers_holding_the_same_version
```

Hai request cùng load `IP16-PRO-1TB` ở version 1 (còn 2 cái), cả hai giữ 2 cái, cả hai commit thành công → **bán quá hàng**. Với
expected version, writer thứ hai nhận `ConcurrencyConflictException`, Wolverine retry trên dữ liệu mới, và lúc đó luật từ chối. Test
in-memory vẫn xanh vì adapter in-memory luôn kiểm tra version. Đó là lý do cần cả test với PostgreSQL thật.

## 🔭 Quan sát

1. Bật PostgreSQL (`docker compose up -d postgres`), chạy API (môi trường Development tạo bảng Marten và demo stock):

   ```powershell
   dotnet run --project labs/32-event-sourcing/solution/src/ShopFlow.Bootstrapper
   ```

2. Ghi vài event cho `CASE-01`:

   ```powershell
   Invoke-RestMethod -Method Post -Uri http://localhost:5090/api/v1/inventory/CASE-01/receipts -ContentType application/json -Body '{"quantity":10}'
   ```

   ```powershell
   Invoke-RestMethod -Method Post -Uri http://localhost:5090/api/v1/inventory/CASE-01/adjustments -ContentType application/json -Body '{"delta":-3,"reason":"Damaged"}'
   ```

   (Cổng 5090 theo `launchSettings.json`.)
3. Xem lịch sử: `GET /api/v1/inventory/CASE-01/history`. Mỗi dòng có version, thời điểm, mô tả, số tồn sau event.
4. Xem event store bằng SQL (`psql -h localhost -p 5433 -U shopflow shopflow`, mật khẩu demo `shopflow_dev`):

   ```sql
   SELECT stream_id, version, type, data, timestamp FROM inventory.mt_events WHERE stream_id = 'CASE-01' ORDER BY version;
   SELECT id, version FROM inventory.mt_streams;
   ```

   → `version` của `mt_streams` = số event của stream. Đó là con số mà expected version so sánh.
5. Thử "sửa quá khứ" (chỉ trên database local!):

   ```sql
   UPDATE inventory.mt_events SET data = jsonb_set(data, '{quantity}', '1000') WHERE stream_id = 'CASE-01' AND version = 1;
   ```

   Gọi lại `/history`: con số đổi, **không có dấu vết** ai sửa, sửa khi nào. Nếu stream đã có snapshot (≥ 50 event), `GET /inventory/CASE-01`
   (đọc từ snapshot) và `/history` (replay từ đầu) sẽ **ra hai con số khác nhau**. Trả lại giá trị cũ sau khi xem xong.
6. Sau 50 event của một SKU: `SELECT id, data FROM inventory.mt_doc_stocksnapshot;` → snapshot với `version` 50.

## ✅ Kiểm chứng

```powershell
dotnet test --solution labs/32-event-sourcing/solution/ShopFlow.slnx -- --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

```powershell
dotnet test --solution labs/32-event-sourcing/solution/ShopFlow.slnx
```

- Không Docker: **637/637** xanh.
- Có Docker (PostgreSQL + RabbitMQ qua Testcontainers): **683/683** xanh.
- `start/`: build xanh, **8** test nhanh đỏ (6 TODO).

## 🎤 Góc phỏng vấn

**1. Event Sourcing là gì? Khác "lưu domain event" thế nào?**
ES lưu **chuỗi event là nguồn sự thật duy nhất**. State hiện tại được tính bằng cách fold các event. Lưu domain event bên cạnh state
(audit log, outbox) thì state vẫn là nguồn sự thật, event chỉ là bản sao, và hai thứ có thể lệch nhau. Trong ES, không có event thì
state không đổi.

**2. Vì sao `Apply` không được kiểm tra business rule?**
Event là fact đã xảy ra, có thể dưới luật cũ. Nếu `Apply` kiểm tra luật của hôm nay thì replay lịch sử có thể ném exception và stream
không load được nữa (💥 3). Luật nằm ở method quyết định: kiểm tra trên state hiện tại rồi raise event. `Apply` phải deterministic:
không đồng hồ, không I/O, không random.

**3. Optimistic concurrency trong event store hoạt động thế nào?**
Mỗi stream có version (số event). Writer load ở version N, append kèm expected version. Store kiểm tra nguyên tử: stream vẫn ở N thì
ghi, không thì từ chối. Writer thua sẽ load lại, quyết định lại (có thể bị luật từ chối), rồi retry. Marten: expected version = version
**sau** khi append. Lỗi là `EventStreamUnexpectedMaxEventIdException` (một `ConcurrencyException`).

**4. Một stream nên chứa gì? Có nên một stream cho tất cả?**
Một stream cho **một aggregate instance** (ranh giới consistency). Stream là đơn vị của concurrency: stream quá to thì mọi writer
tranh nhau một version. Stream quá nhỏ thì luật cần nhiều stream không còn atomic. Ở ShopFlow: một stream mỗi SKU.

**5. Snapshot là gì? Khi nào cần?**
Snapshot là state đã fold tại version N, lưu lại để lần load sau chỉ replay event sau N. Nó là **cache**: xoá được, dựng lại được từ
event. Chỉ cần khi stream dài và đo thấy load chậm. Phải có cách vô hiệu hoá khi `Apply` thay đổi (shape/version của snapshot).

**6. Event đã lưu bị sai thì sửa thế nào?**
Không sửa. Ghi **event bù trừ** (`StockAdjusted`, `ReceiptCorrection`). Lịch sử giữ cả lỗi lẫn cách sửa, đó chính là giá trị kiểm
toán. Sửa trực tiếp event làm mất dấu vết, làm snapshot/projection lệch với event, và phá vỡ niềm tin vào store.

**7. Thay đổi schema event (versioning) thế nào?**
Thêm field optional thì tương thích, không cần làm gì. Đổi tên/ý nghĩa thì dùng type name mới (`stock_adjusted_v2`) và **upcaster**
chuyển JSON cũ sang hình dạng mới khi đọc. Ý nghĩa nghiệp vụ khác hẳn thì tạo event mới. Viết lại stream là phương án cuối. Map type
name tường minh để đổi tên class không làm mồ côi event cũ.

**8. Query "tất cả SKU sắp hết hàng" trong ES làm sao?**
Không query event store trực tiếp kiểu `WHERE`. Ta xây **projection/read model** từ event (inline: cùng transaction; async: eventual
consistency). Đó là CQRS (Lab 17) ở mức lưu trữ, và là nội dung Lab 33.

**9. Khi nào không nên dùng Event Sourcing?**
CRUD đơn giản, domain chưa ổn định, yêu cầu xoá dữ liệu cá nhân (GDPR) mà chưa có thiết kế (crypto-shredding), đội chưa quen
eventual consistency. ES là quyết định theo aggregate, không áp cho cả hệ thống.

**10. Event store khác message broker (Kafka) thế nào?**
Event store đọc được **một stream theo aggregate** và có **optimistic concurrency** theo stream: đó là thứ để làm nguồn sự thật cho
aggregate. Broker là kênh phân phối: topic theo partition, không có "append nếu version = N". Có thể publish event từ store ra broker
(outbox, Lab 28), nhưng broker không thay được store.

**11. "Temporal query" là gì?**
Hỏi state tại một thời điểm hoặc version trong quá khứ: replay đến timestamp/version đó (Marten:
`FetchStreamAsync(key, version: …)` hoặc `timestamp: …`). Đây là khả năng mà lưu state không có được nếu không làm thêm.

## 📚 Đọc thêm

- ⭐ [Event Sourcing — Martin Fowler](https://martinfowler.com/eaaDev/EventSourcing.html) — mọi thay đổi là một event; Complete Rebuild,
  Temporal Query, Event Replay; event dạng chênh lệch dễ đảo ngược; gateway tắt khi replay; snapshot là tối ưu.
- ⭐ [Event Sourcing pattern — Azure Architecture Center](https://learn.microsoft.com/en-us/azure/architecture/patterns/event-sourcing)
  — append-only system of record, stream theo entity, rehydration, optimistic concurrency, idempotent handler, versioning (tolerant
  deserialization, upcasting), snapshot mỗi N event, crypto-shredding, broker không thay được event store.
- [Marten as Event Store](https://martendb.io/events/) — event, stream, projection inline/async/live; event type phải public và
  round-trip được qua serializer.
- [Appending Events — Marten](https://martendb.io/events/appending.html) — `StartStream`, `Append` với expected version (version sau khi
  append), `AppendOptimistic`, `AppendExclusive`, `FetchForWriting`.
- [Events Versioning — Marten](https://martendb.io/events/versioning.html) — type name snake_case, `MapEventType`, schema version suffix,
  upcasting (CLR hoặc JSON), "đừng đổi dữ liệu quá khứ, hãy bù trừ".
- [Live Aggregation — Marten](https://martendb.io/events/projections/live-aggregates.html) — `AggregateStreamAsync`, time travel theo
  version/timestamp, bắt đầu từ state có sẵn (snapshot), snapshot theo khoảng chứ không sau mỗi event.

## 🧯 Lỗi thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|---|---|---|
| `Inventory_handles_a_command_delivered_twice_only_once` thỉnh thoảng đỏ khi chạy cả suite | `TrackActivity()` mặc định chờ 5s, chuỗi cascade chạy lâu hơn khi máy bận (nhiều container) | `TrackActivity(TimeSpan.FromSeconds(30))` (sửa 2026-12-20, giống Lab 35) |
| `NotSupportedException: As of Marten 9.0, only asynchronous data access is supported` | Gọi `Query<T>().Count()` / `Load` đồng bộ | Dùng bản async (`CountAsync`, `LoadAsync`) |
| `CountAsync` mơ hồ (ambiguous) | File có cả `using Microsoft.EntityFrameworkCore` và Marten | Gọi `Marten.QueryableExtensions.CountAsync(...)` |
| `Marten.Exceptions.ExistingStreamIdCollisionException` không bị bắt | Marten 9 ném kiểu của nó, không phải kiểu `JasperFx.Events` cùng tên | Bắt cả hai (`IsStreamCollision`) |
| Writer thứ hai luôn thất bại dù không ai ghi | Truyền expected version = version **trước** append | Marten cần version **sau**: `loaded + events.Count` |
| Event cũ ném `UnknownEventTypeException` / `InvalidCastException` | Đổi tên class/shape mà không map type name hay upcast (💥 1) | `MapEventType` tường minh + `Upcast` + test đọc event cũ |
| Replay ném `DomainException` | `Apply` tạo value object/kiểm tra luật (💥 3) | `Apply` chỉ dùng giá trị nguyên thuỷ của event |
| Điều chỉnh "biến mất" sau khi load lại | State đổi mà không raise event (💥 2), hoặc quên `SaveChangesAsync` | Mọi thay đổi qua `Raise`; unit of work append |
| `GET /inventory/{sku}` và `/history` lệch nhau | Snapshot cũ sau khi đổi `Apply`, hoặc event bị sửa tay | Tăng `StockSnapshot.CurrentShape` / xoá snapshot; không sửa event |
| Mảng `[]` trong event so sánh `ShouldBe` thất bại | Record so sánh `IReadOnlyList` theo **tham chiếu** | So từng field hoặc dùng `ShouldBe` trên chính list |
| Demo stock bị nhân đôi | Seed bằng `Append` mỗi lần khởi động | `PrepareAsync` chỉ `StartStream` khi `FetchStreamStateAsync` = null |
| `reason` gửi lên là số (`"0"`) vẫn qua | `Enum.TryParse` chấp nhận chuỗi số | Endpoint từ chối chuỗi số; validator từ chối `Unspecified` |

## 🧠 Quiz

Làm [`QUIZ.md`](QUIZ.md): 30 câu (tiếng Anh), đạt **≥ 25/30**.
